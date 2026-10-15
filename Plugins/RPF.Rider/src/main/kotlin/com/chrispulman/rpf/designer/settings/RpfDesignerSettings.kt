package com.chrispulman.rpf.designer.settings

import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.components.PersistentStateComponent
import com.intellij.openapi.components.Service
import com.intellij.openapi.components.State
import com.intellij.openapi.components.Storage
import com.intellij.openapi.options.BoundConfigurable
import com.intellij.openapi.ui.DialogPanel
import com.intellij.ui.dsl.builder.bindIntText
import com.intellij.ui.dsl.builder.bindSelected
import com.intellij.ui.dsl.builder.bindText
import com.intellij.ui.dsl.builder.panel

@Service(Service.Level.APP)
@State(name = "RpfDesignerSettings", storages = [Storage("rpf-xaml-designer.xml")])
class RpfDesignerSettings : PersistentStateComponent<RpfDesignerSettings.State> {
    class State {
        var dotnetPath: String = ""
        var renderDelayMs: Int = 250
        var enableForAllXaml: Boolean = false
        var darkSurface: Boolean = false
        var showGrid: Boolean = false
    }

    private var state = State()

    override fun getState(): State = state

    override fun loadState(state: State) {
        this.state = state
    }

    companion object {
        fun getInstance(): State = ApplicationManager.getApplication().getService(RpfDesignerSettings::class.java).state
    }
}

class RpfDesignerConfigurable : BoundConfigurable("RPF XAML Designer") {
    override fun createPanel(): DialogPanel {
        val state = RpfDesignerSettings.getInstance()
        return panel {
            row("dotnet executable:") {
                textField()
                    .bindText(state::dotnetPath)
                    .comment("Leave empty to search DOTNET_ROOT, PATH and the standard install locations. .NET 10 or newer is required.")
            }
            row("Render delay (ms):") {
                intTextField(50..5000)
                    .bindIntText(state::renderDelayMs)
                    .comment("Pause after typing before the design surface is re-rendered.")
            }
            row {
                checkBox("Use the designer for every XAML file (not only RPF projects)").bindSelected(state::enableForAllXaml)
            }
            row {
                checkBox("Dark design surface background").bindSelected(state::darkSurface)
            }
        }
    }
}
