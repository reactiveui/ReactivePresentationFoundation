package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.host.DesignerHost
import com.chrispulman.rpf.designer.host.RenderRequest
import com.chrispulman.rpf.designer.Observations
import com.chrispulman.rpf.designer.settings.RpfDesignerSettings
import com.intellij.ide.trustedProjects.TrustedProjects
import com.intellij.openapi.project.Project
import com.intellij.openapi.vfs.LocalFileSystem
import java.nio.file.Files
import java.nio.file.Path
import java.util.concurrent.TimeUnit

class DesignerProjectTrustTest(private val results: Observations, private val project: Project, private val samples: Path) {
    private fun file(name: String) = LocalFileSystem.getInstance().refreshAndFindFileByNioFile(
        Files.writeString(samples.resolve(name), "<Grid />")
    )!!

    fun testUntrustedProjectCannotOpenOrRenderDesigner() {
        val settings = RpfDesignerSettings.getInstance()
        val enableForAllXaml = settings.enableForAllXaml
        val wasTrusted = TrustedProjects.isProjectTrusted(project)
        try {
            settings.enableForAllXaml = true
            TrustedProjects.setProjectTrusted(project, false)
            val file = file("Untrusted.xaml")

            results.truth(false, RpfXamlEditorProvider().accept(project, file))

            val result = project.getService(DesignerHost::class.java).render(request(file.path)).get(1, TimeUnit.SECONDS)
            results.truth(false, result.ok)
            results.compare("Trust this project before using the RPF XAML Designer.", result.diagnostics.single().message)
        } finally {
            TrustedProjects.setProjectTrusted(project, wasTrusted)
            settings.enableForAllXaml = enableForAllXaml
        }
    }

    fun testTrustedProjectKeepsDesignerAvailable() {
        val settings = RpfDesignerSettings.getInstance()
        val enableForAllXaml = settings.enableForAllXaml
        val wasTrusted = TrustedProjects.isProjectTrusted(project)
        try {
            settings.enableForAllXaml = true
            TrustedProjects.setProjectTrusted(project, true)
            val file = file("Trusted.xaml")

            results.truth(RpfXamlEditorProvider().accept(project, file))
        } finally {
            TrustedProjects.setProjectTrusted(project, wasTrusted)
            settings.enableForAllXaml = enableForAllXaml
        }
    }

    private fun request(filePath: String) = RenderRequest(
        xaml = "<Grid />",
        filePath = filePath,
        projectDirectory = project.basePath,
        width = 800,
        height = 600,
        scale = 1.0,
        dark = false,
    )
}
