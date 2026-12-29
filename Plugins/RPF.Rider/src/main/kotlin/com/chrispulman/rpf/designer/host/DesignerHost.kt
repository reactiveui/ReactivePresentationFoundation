package com.chrispulman.rpf.designer.host

import com.chrispulman.rpf.designer.settings.RpfDesignerSettings
import com.intellij.ide.trustedProjects.TrustedProjects
import com.intellij.ide.plugins.PluginManagerCore
import com.intellij.openapi.Disposable
import com.intellij.openapi.components.Service
import com.intellij.openapi.diagnostic.Logger
import com.intellij.openapi.extensions.PluginId
import com.intellij.openapi.project.Project
import java.io.BufferedReader
import java.io.BufferedWriter
import java.io.File
import java.io.InputStreamReader
import java.io.OutputStreamWriter
import java.nio.file.Files
import java.nio.file.Path
import java.util.Base64
import java.util.concurrent.CompletableFuture
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit
import java.util.concurrent.atomic.AtomicInteger
import javax.imageio.ImageIO

/**
 * Owns the cross-platform .NET designer host process and serialises render requests to it.
 * The host compiles XAML with the RPF compiler and renders it with the RPF Skia renderer, so the preview
 * is the same pixels the RPF runtime produces on Windows, Linux and macOS.
 */
@Service(Service.Level.PROJECT)
class DesignerHost(private val project: Project) : Disposable {
    private val log = Logger.getInstance(DesignerHost::class.java)
    private val ids = AtomicInteger()
    private val pending = ConcurrentHashMap<Int, CompletableFuture<RenderResult>>()
    private val worker = Executors.newSingleThreadExecutor { r -> Thread(r, "RPF designer host writer").apply { isDaemon = true } }
    private val lock = Any()
    private var process: Process? = null
    private var writer: BufferedWriter? = null

    /** Known once the host process has started; null before the first render. */
    @Volatile
    var capabilities: HostCapabilities? = null
        private set

    fun render(request: RenderRequest): CompletableFuture<RenderResult> {
        val id = ids.incrementAndGet()
        if (!TrustedProjects.isProjectTrusted(project)) {
            return CompletableFuture.completedFuture(failure(id, UntrustedProjectMessage))
        }

        val future = CompletableFuture<RenderResult>()
        pending[id] = future
        worker.execute {
            try {
                check(TrustedProjects.isProjectTrusted(project)) { UntrustedProjectMessage }
                val json = Json.write(
                    mapOf(
                        "id" to id,
                        "command" to "render",
                        "xaml" to request.xaml,
                        "filePath" to request.filePath,
                        "projectDirectory" to request.projectDirectory,
                        "width" to request.width,
                        "height" to request.height,
                        "scale" to request.scale,
                        "dark" to request.dark,
                    ),
                )
                synchronized(lock) {
                    val w = ensureProcess()
                    w.write(json)
                    w.write("\n")
                    w.flush()
                }
            } catch (e: Exception) {
                pending.remove(id)?.complete(failure(id, e.message ?: e.javaClass.simpleName))
            }
        }
        // A render that never answers must not wedge the editor.
        future.orTimeout(120, TimeUnit.SECONDS).whenComplete { _, error ->
            if (error != null) pending.remove(id)
        }
        return future
    }

    private fun failure(id: Int, message: String) =
        RenderResult(id, false, null, 0, 0, null, emptyList(), listOf(HostDiagnostic("error", message, 1, 1)))

    private fun ensureProcess(): BufferedWriter {
        process?.let { if (it.isAlive) return writer!! }
        val dotnet = findDotnet() ?: throw IllegalStateException(
            "The .NET SDK/runtime was not found. Install .NET 10 or newer, or set the path in Settings | Tools | RPF XAML Designer.",
        )
        val dll = hostPath() ?: throw IllegalStateException("The bundled RPF.Designer.Host is missing from the plugin installation.")
        val builder = ProcessBuilder(dotnet, dll.toString())
        builder.environment()["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
        builder.environment()["DOTNET_NOLOGO"] = "1"
        val started = builder.start()
        process = started
        writer = BufferedWriter(OutputStreamWriter(started.outputStream, Charsets.UTF_8))
        Thread({ readOutput(started) }, "RPF designer host reader").apply { isDaemon = true }.start()
        Thread({ started.errorStream.bufferedReader().forEachLine { log.warn("host: $it") } }, "RPF designer host stderr")
            .apply { isDaemon = true }
            .start()
        return writer!!
    }

    private fun readOutput(started: Process) {
        try {
            BufferedReader(InputStreamReader(started.inputStream, Charsets.UTF_8)).forEachLine { line ->
                try {
                    val root = Json.parse(line) as? Map<*, *> ?: return@forEachLine
                    if (root["ready"] == true) {
                        val supported = (root["supported"] as? List<*>).orEmpty().mapNotNull { it as? String }.toSet()
                        capabilities = HostCapabilities(root["platform"] as? String ?: "", supported)
                        return@forEachLine
                    }
                    val id = (root["id"] as? Double)?.toInt() ?: return@forEachLine
                    pending.remove(id)?.complete(toResult(id, root))
                } catch (e: Exception) {
                    log.warn("Bad host response", e)
                }
            }
        } finally {
            val message = "The designer host exited."
            pending.keys.toList().forEach { pending.remove(it)?.complete(failure(it, message)) }
        }
    }

    private fun toResult(id: Int, root: Map<*, *>): RenderResult {
        val png = root["png"] as? String
        val image = png?.let { ImageIO.read(Base64.getDecoder().decode(it).inputStream()) }
        val elements = (root["elements"] as? List<*>).orEmpty().mapNotNull { e ->
            val m = e as? Map<*, *> ?: return@mapNotNull null
            DesignElement(
                index = num(m["index"]).toInt(),
                type = m["type"] as? String ?: "",
                name = m["name"] as? String,
                line = num(m["line"]).toInt(),
                column = num(m["column"]).toInt(),
                x = num(m["x"]),
                y = num(m["y"]),
                width = num(m["width"]),
                height = num(m["height"]),
                depth = num(m["depth"]).toInt(),
                parent = num(m["parent"]).toInt(),
                values = (m["values"] as? Map<*, *>).orEmpty().entries.associate { it.key.toString() to it.value.toString() },
            )
        }
        val diagnostics = (root["diagnostics"] as? List<*>).orEmpty().mapNotNull { d ->
            val m = d as? Map<*, *> ?: return@mapNotNull null
            HostDiagnostic(m["severity"] as? String ?: "error", m["message"] as? String ?: "", num(m["line"]).toInt(), num(m["column"]).toInt())
        }
        val types = (root["types"] as? Map<*, *>).orEmpty().entries.associate { (key, list) ->
            key.toString() to (list as? List<*>).orEmpty().mapNotNull { p ->
                val m = p as? Map<*, *> ?: return@mapNotNull null
                PropInfo(m["n"] as? String ?: return@mapNotNull null, m["k"] as? String ?: "string", m["c"] as? String ?: "Other", (m["e"] as? List<*>).orEmpty().map { it.toString() })
            }
        }
        return RenderResult(id, root["ok"] == true, image, num(root["width"]).toInt(), num(root["height"]).toInt(), root["rootType"] as? String, elements, diagnostics, types)
    }

    private fun num(value: Any?) = (value as? Double) ?: 0.0

    private fun hostPath(): Path? {
        val plugin = PluginManagerCore.getPlugin(PluginId.getId("com.chrispulman.rpf.designer")) ?: return null
        val dll = plugin.pluginPath.resolve("host").resolve("RPF.Designer.Host.dll")
        return if (Files.exists(dll)) dll else null
    }

    private fun findDotnet(): String? {
        val configured = RpfDesignerSettings.getInstance().dotnetPath.trim()
        if (configured.isNotEmpty() && File(configured).exists()) return configured
        val exe = if (System.getProperty("os.name").startsWith("Windows")) "dotnet.exe" else "dotnet"
        val candidates = ArrayList<File>()
        System.getenv("DOTNET_ROOT")?.let { candidates.add(File(it, exe)) }
        System.getenv("PATH")?.split(File.pathSeparator)?.forEach { candidates.add(File(it, exe)) }
        candidates.add(File("C:\\Program Files\\dotnet", exe))
        candidates.add(File("/usr/local/share/dotnet", exe))
        candidates.add(File("/usr/share/dotnet", exe))
        candidates.add(File("/usr/lib/dotnet", exe))
        candidates.add(File("/opt/homebrew/opt/dotnet/libexec", exe))
        candidates.add(File(System.getProperty("user.home"), ".dotnet/$exe"))
        return candidates.firstOrNull { it.isFile }?.absolutePath
    }

    override fun dispose() {
        synchronized(lock) {
            try {
                writer?.write("{\"command\":\"shutdown\"}\n")
                writer?.flush()
            } catch (_: Exception) {
            }
            process?.destroy()
        }
        worker.shutdownNow()
    }

    private companion object {
        const val UntrustedProjectMessage = "Trust this project before using the RPF XAML Designer."
    }
}
