package com.chrispulman.rpf.designer.editor

import com.chrispulman.rpf.designer.host.DesignerHost
import com.chrispulman.rpf.designer.host.RenderRequest
import com.chrispulman.rpf.designer.settings.RpfDesignerSettings
import com.intellij.ide.trustedProjects.TrustedProjects
import com.intellij.testFramework.fixtures.BasePlatformTestCase
import java.util.concurrent.TimeUnit

class DesignerProjectTrustTest : BasePlatformTestCase() {
    fun testUntrustedProjectCannotOpenOrRenderDesigner() {
        val settings = RpfDesignerSettings.getInstance()
        val enableForAllXaml = settings.enableForAllXaml
        val wasTrusted = TrustedProjects.isProjectTrusted(project)
        try {
            settings.enableForAllXaml = true
            TrustedProjects.setProjectTrusted(project, false)
            val file = myFixture.configureByText("Untrusted.xaml", "<Grid />").virtualFile

            assertFalse(RpfXamlEditorProvider().accept(project, file))

            val result = project.getService(DesignerHost::class.java).render(request(file.path)).get(1, TimeUnit.SECONDS)
            assertFalse(result.ok)
            assertEquals("Trust this project before using the RPF XAML Designer.", result.diagnostics.single().message)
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
            val file = myFixture.configureByText("Trusted.xaml", "<Grid />").virtualFile

            assertTrue(RpfXamlEditorProvider().accept(project, file))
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
