package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.settings.RpfDesignerSettings
import com.intellij.ide.trustedProjects.TrustedProjects
import com.intellij.openapi.fileEditor.FileEditor
import com.intellij.openapi.fileEditor.FileEditorPolicy
import com.intellij.openapi.fileEditor.FileEditorProvider
import com.intellij.openapi.fileEditor.TextEditor
import com.intellij.openapi.fileEditor.TextEditorWithPreview
import com.intellij.openapi.fileEditor.impl.text.TextEditorProvider
import com.intellij.openapi.project.DumbAware
import com.intellij.openapi.project.Project
import com.intellij.openapi.roots.ProjectFileIndex
import com.intellij.openapi.util.JDOMUtil
import com.intellij.openapi.vfs.VFileProperty
import com.intellij.openapi.vfs.VirtualFile

/** Replaces the default XAML editor with a code + design split for RPF projects. */
class RpfXamlEditorProvider : FileEditorProvider, DumbAware {
    override fun accept(project: Project, file: VirtualFile): Boolean =
        TrustedProjects.isProjectTrusted(project) && file.isValid && file.extension.equals("xaml", ignoreCase = true) &&
            (RpfDesignerSettings.getInstance().enableForAllXaml || RpfProjectDetector.isRpfFile(project, file))

    override fun createEditor(project: Project, file: VirtualFile): FileEditor {
        val text = TextEditorProvider.getInstance().createEditor(project, file) as TextEditor
        val design = DesignerPreviewEditor(project, file, text)
        return RpfXamlEditor(text, design)
    }

    override fun getEditorTypeId(): String = "rpf-xaml-designer"

    override fun getPolicy(): FileEditorPolicy = FileEditorPolicy.HIDE_DEFAULT_EDITOR
}

/** Code and design side by side, like the Visual Studio WPF designer. */
class RpfXamlEditor(text: TextEditor, val design: DesignerPreviewEditor) :
    TextEditorWithPreview(text, design, "RPF XAML Designer", Layout.SHOW_EDITOR_AND_PREVIEW)

/** Detects whether a XAML file belongs to a project built with the RPF SDK or packages. */
object RpfProjectDetector {
    private val cache = HashMap<String, Pair<Long, Boolean>>()

    fun isRpfFile(ide: Project, file: VirtualFile): Boolean {
        var dir: VirtualFile? = file.parent
        var depth = 0
        while (dir != null && depth < 10) {
            val project = dir.children.firstOrNull { it.extension.equals("csproj", true) || it.extension.equals("fsproj", true) }
            if (project != null) return projectUsesRpf(project)
            dir = dir.parent
            depth++
        }
        return linkedDirectory(ide, file) != null
    }

    // A sibling SDK project can link pages outside its own directory. Only
    // consider explicit Page includes in the same trusted content root.
    fun linkedDirectory(ide: Project, file: VirtualFile): VirtualFile? {
        val folder = file.parent ?: return null
        val parent = folder.parent ?: return null
        val index = ProjectFileIndex.getInstance(ide)
        val root = index.getContentRootForFile(file) ?: return null
        if (index.getContentRootForFile(parent) != root) return null
        val prefix = "../" + folder.name + "/"
        for (dir in parent.children) {
            if (!dir.isDirectory || dir == folder || dir.`is`(VFileProperty.SYMLINK) || index.getContentRootForFile(dir) != root) continue
            val owner = dir.children.singleOrNull { it.extension.equals("csproj", true) || it.extension.equals("fsproj", true) } ?: continue
            if (owner.`is`(VFileProperty.SYMLINK) || !projectUsesRpf(owner)) continue
            val document = try {
                JDOMUtil.load(owner.contentsToByteArray())
            } catch (_: java.io.IOException) {
                continue
            } catch (_: org.jdom.JDOMException) {
                continue
            }
            for (group in document.getChildren("ItemGroup", document.namespace)) {
                for (page in group.getChildren("Page", document.namespace)) {
                    val path = page.getAttributeValue("Include")?.replace('\\', '/') ?: continue
                    if (path == prefix + file.name || path == prefix + "*.xaml") return dir
                }
            }
        }
        return null
    }

    private fun projectUsesRpf(project: VirtualFile): Boolean {
        val stamp = project.modificationStamp
        cache[project.path]?.let { if (it.first == stamp) return it.second }
        var uses = scan(project)
        var dir: VirtualFile? = project.parent
        var depth = 0
        // Directory.Build.props / global.json can supply the SDK or package references.
        while (!uses && dir != null && depth < 8) {
            uses = dir.children.filter { it.name == "Directory.Build.props" || it.name == "Directory.Packages.props" || it.name == "global.json" }.any(::scan)
            dir = dir.parent
            depth++
        }
        cache[project.path] = stamp to uses
        return uses
    }

    private fun scan(file: VirtualFile): Boolean = try {
        val text = String(file.contentsToByteArray(), Charsets.UTF_8)
        text.contains("RPF.Sdk", ignoreCase = true) || Regex("""Include\s*=\s*"RPF\.""", RegexOption.IGNORE_CASE).containsMatchIn(text)
    } catch (_: Exception) {
        false
    }
}
