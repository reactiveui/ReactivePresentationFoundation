package com.chrispulman.rpf.designer

import com.chrispulman.rpf.designer.editor.DesignerEditorIntegrationTest
import com.chrispulman.rpf.designer.editor.DesignerProjectTrustTest
import com.chrispulman.rpf.designer.host.Json
import com.chrispulman.rpf.designer.xaml.XamlScannerTest
import com.intellij.ide.impl.OpenProjectTask
import com.intellij.ide.trustedProjects.TrustedProjects
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.application.ApplicationStarter
import com.intellij.openapi.application.EDT
import com.intellij.openapi.module.ModuleManager
import com.intellij.openapi.project.ex.ProjectManagerEx
import com.intellij.openapi.roots.ModuleRootModificationUtil
import com.intellij.openapi.util.Disposer
import com.intellij.openapi.vfs.LocalFileSystem
import java.nio.file.Files
import java.nio.file.Path
import java.nio.file.StandardCopyOption
import kotlin.system.exitProcess
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.runBlocking

class Observations {
    val values = mutableListOf<Map<String, Any?>>()

    fun compare(expected: Any?, actual: Any?, tolerance: Double? = null, message: String = "") {
        values.add(mapOf("expected" to expected, "actual" to actual, "tolerance" to tolerance, "message" to message))
    }

    fun truth(expected: Boolean, actual: Boolean) = compare(expected, actual)
    fun truth(actual: Boolean) = compare(true, actual)
    fun truth(message: String, actual: Boolean) = compare(true, actual, message = message)
    fun isNull(actual: Any?) = compare(true, actual == null)
    fun notNull(message: String, actual: Any?) = truth(message, actual != null)
    fun notNull(actual: Any?) = compare(true, actual != null)
    fun same(expected: Any?, actual: Any?) = compare(true, expected === actual)
}

class DesignerChecks : ApplicationStarter {
    private val cases = linkedMapOf<String, Any>()

    override val requiredModality: Int get() = ApplicationStarter.NOT_IN_EDT

    override fun main(args: List<String>) = runBlocking<Unit>(Dispatchers.EDT) {
        try {
            val output = Path.of(System.getProperty("rpf.results"))
            Files.createDirectories(output.parent)
            scenario("buildsTreeWithOffsets") { scanner.buildsTreeWithOffsets() }
            scenario("resolvesPathsAndFindsInnermost") { scanner.resolvesPathsAndFindsInnermost() }
            scenario("mapsHostPositionsToOffsets") { scanner.mapsHostPositionsToOffsets() }
            scenario("toleratesIncompleteDocuments") { scanner.toleratesIncompleteDocuments() }
            scenario("propertyElementsAreFlagged") { scanner.propertyElementsAreFlagged() }
            scenario("jsonRoundTrips") { scanner.jsonRoundTrips() }
            scenario("testUntrustedProjectCannotOpenOrRenderDesigner") { trust.testUntrustedProjectCannotOpenOrRenderDesigner() }
            scenario("testTrustedProjectKeepsDesignerAvailable") { trust.testTrustedProjectKeepsDesignerAvailable() }
            scenario("testSampleViewsOpenAndRender") { editor.testSampleViewsOpenAndRender() }
            scenario("testClickSelectsElementAndMovesCaret") { editor.testClickSelectsElementAndMovesCaret() }
            scenario("testEditsApplyToDocumentRerenderAndUndo") { editor.testEditsApplyToDocumentRerenderAndUndo() }
            scenario("testSyntaxErrorKeepsLastGoodImageAndReportsLine") { editor.testSyntaxErrorKeepsLastGoodImageAndReportsLine() }
            scenario("testClickingAComponentShowsItsFullPropertyEditor") { editor.testClickingAComponentShowsItsFullPropertyEditor() }
            scenario("testTypingInTheXamlUpdatesTheLiveView") { editor.testTypingInTheXamlUpdatesTheLiveView() }
            scenario("testUnsupportedControlsAreNotOffered") { editor.testUnsupportedControlsAreNotOffered() }
            Files.writeString(output, Json.write(cases))
        } catch (e: Throwable) {
            e.printStackTrace()
            exitProcess(1)
        }
        exitProcess(0)
    }

    private suspend fun scenario(name: String, run: suspend Fixture.() -> Unit) {
        val results = Observations()
        val samples = Files.createTempDirectory("rpf-samples")
        println("Running $name")
        try {
            Fixture(results, samples).use { it.run() }
            cases[name] = results.values
        } catch (e: Throwable) {
            e.printStackTrace()
            cases[name] = e.stackTraceToString()
        } finally {
            samples.toFile().deleteRecursively()
        }
    }

    private class Fixture(val results: Observations, val samples: Path) : AutoCloseable {
        val scanner = XamlScannerTest(results)
        private val lifetime = Disposer.newDisposable()
        private val manager = ProjectManagerEx.getInstanceEx()
        private val created = lazy { checkNotNull(manager.openProject(samples, OpenProjectTask.build())) }
        private val project by created
        val trust by lazy { DesignerProjectTrustTest(results, project, samples) }
        val editor by lazy {
            val source = Path.of(System.getProperty("rpf.samples"))
            source.toFile().walkTopDown()
                .onEnter { it.name !in setOf("bin", "obj", ".idea", ".vs") }
                .filter { it.isFile }
                .forEach { f ->
                    val target = samples.resolve(source.relativize(f.toPath()).toString())
                    Files.createDirectories(target.parent)
                    Files.copy(f.toPath(), target, StandardCopyOption.REPLACE_EXISTING)
                }
            val root = LocalFileSystem.getInstance().refreshAndFindFileByNioFile(samples)!!
            TrustedProjects.setProjectTrusted(project, true)
            val module = ApplicationManager.getApplication().runWriteAction<com.intellij.openapi.module.Module> {
                ModuleManager.getInstance(project).newModule(samples.resolve("designer.iml"), "EMPTY_MODULE")
            }
            ModuleRootModificationUtil.addContentRoot(module, root)
            DesignerEditorIntegrationTest(results, project, samples, lifetime)
        }

        override fun close() {
            Disposer.dispose(lifetime)
            if (created.isInitialized()) manager.closeAndDispose(project)
        }
    }
}
