import org.jetbrains.intellij.platform.gradle.TestFrameworkType

plugins {
    id("java")
    id("org.jetbrains.kotlin.jvm") version "2.5.0"
    id("org.jetbrains.intellij.platform") version "2.20.1"
}

group = "com.chrispulman.rpf"
version = providers.gradleProperty("pluginVersion").get()

kotlin {
    compilerOptions {
        jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_21)
    }
}


repositories {
    mavenCentral()
    intellijPlatform {
        defaultRepositories()
    }
}

val hostProject = layout.projectDirectory.dir("../RPF.Designer.Host")
// -PhostDir=<dir> uses an already published host instead of running dotnet publish (used for the Linux test run).
val hostOutput = providers.gradleProperty("hostDir").map { layout.projectDirectory.dir(it) }.orElse(layout.buildDirectory.dir("designer-host"))

dependencies {
    intellijPlatform {
        val localPath = providers.gradleProperty("riderLocalPath").orNull
        if (!localPath.isNullOrBlank()) {
            local(localPath)
        } else if (providers.gradleProperty("testPlatform").orNull == "idea") {
            // Headless tests cannot run on Rider itself (it needs a backend solution); IntelliJ IDEA shares the platform.
            intellijIdea(providers.gradleProperty("riderVersion"))
        } else {
            rider(providers.gradleProperty("riderVersion"), configure = { useInstaller = false })
        }
        testFramework(TestFrameworkType.Platform)
    }
    testImplementation("junit:junit:4.13.2")
    // Align the IDE test framework's transitive modules without changing the plugin runtime.
    add("intellijPlatformTestDependencies", platform("io.opentelemetry:opentelemetry-bom:1.69.1"))
    constraints {
        add("intellijPlatformTestDependencies", "com.github.luben:zstd-jni:1.6.0-3")
        add("intellijPlatformTestDependencies", "org.ow2.asm:asm:9.11.1")
        add("intellijPlatformTestDependencies", "org.ow2.asm:asm-tree:9.11.1")
        add("intellijPlatformTestDependencies", "org.ow2.asm:asm-analysis:9.11.1")
        add("intellijPlatformTestDependencies", "tools.jackson.core:jackson-core:3.1.10")
        add("intellijPlatformTestDependencies", "tools.jackson.core:jackson-databind:3.1.10")
    }
}

// The Gradle plugin provisions a separate IDE Starter JVM for testUi even
// when there are no UI-driver tests. Our platform fixtures run in test.
if (!layout.projectDirectory.dir("src/testUi").asFile.isDirectory) {
    configurations.named("testUiImplementation") {
        withDependencies {
            removeAll { it.group == "com.jetbrains.intellij.tools" && it.name.startsWith("ide-starter-") }
        }
    }
}

intellijPlatform {
    pluginConfiguration {
        name = "RPF XAML Designer"
        version = providers.gradleProperty("pluginVersion")
        ideaVersion {
            sinceBuild = "252"
            untilBuild = provider { null }
        }
    }
    buildSearchableOptions = false
}

// Publishes the cross-platform .NET designer host (framework-dependent, ships SkiaSharp natives for Windows, Linux and macOS).
val publishDesignerHost = tasks.register<Exec>("publishDesignerHost") {
    val outDir = hostOutput.get().asFile
    group = "build"
    description = "Publishes RPF.Designer.Host with the .NET SDK."
    val skipPublish = providers.gradleProperty("hostDir").isPresent
    onlyIf { !skipPublish }
    inputs.dir(hostProject.dir("."))
    inputs.property("configuration", "Release")
    outputs.dir(hostOutput)
    workingDir = hostProject.asFile
    commandLine("dotnet", "publish", "-c", "Release", "-o", hostOutput.get().asFile.absolutePath, "--nologo", "-p:DebugType=None", "-p:DebugSymbols=false")
    doLast {
        // Keep only the native runtimes the plugin supports: Windows, Linux and macOS on x64/arm64.
        val keep = setOf("win-x64", "win-arm64", "linux-x64", "linux-arm64", "linux-musl-x64", "osx")
        val out = outDir
        File(out, "runtimes").listFiles()?.filter { it.name !in keep }?.forEach { it.deleteRecursively() }
        out.walkTopDown().filter { it.isFile && (it.extension == "pdb" || it.extension == "xml") }.forEach { it.delete() }
    }
}

tasks {
    runIde {
        // ./gradlew runIde -PopenProject=<path to a solution, project or folder>
        providers.gradleProperty("openProject").orNull?.let { args = listOf(it) }
    }
    prepareTestSandbox {
        dependsOn(publishDesignerHost)
        from(hostOutput) { into("${rootProject.name}/host") }
    }
    test {
        dependsOn(publishDesignerHost)
        systemProperty("rpf.samples", layout.projectDirectory.dir("../../samples").asFile.absolutePath)
        systemProperty("rpf.designer.host", hostOutput.get().asFile.absolutePath)
        testLogging { events("passed", "failed", "skipped"); showStandardStreams = true }
    }
    prepareSandbox {
        dependsOn(publishDesignerHost)
        from(hostOutput) { into("${rootProject.name}/host") }
        from(layout.projectDirectory.file("README.md")) { into(rootProject.name) }
        from(layout.projectDirectory.file("../../LICENSE")) { into(rootProject.name) }
    }
    withType<org.jetbrains.kotlin.gradle.tasks.KotlinCompile>().configureEach {
        compilerOptions.jvmTarget.set(org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_21)
    }
    withType<JavaCompile>().configureEach {
        sourceCompatibility = "21"
        targetCompatibility = "21"
    }
}
