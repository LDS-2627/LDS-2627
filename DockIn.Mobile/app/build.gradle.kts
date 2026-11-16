import org.jetbrains.kotlin.gradle.dsl.JvmTarget

plugins {
    alias(libs.plugins.android.application)
    alias(libs.plugins.kotlin.android)
    alias(libs.plugins.kotlin.compose)
    alias(libs.plugins.detekt)
    jacoco
}

android {
    namespace = "pt.ipp.estg.dockin"
    compileSdk = libs.versions.compileSdk.get().toInt()

    defaultConfig {
        applicationId = "pt.ipp.estg.dockin"
        minSdk = libs.versions.minSdk.get().toInt()
        targetSdk = libs.versions.targetSdk.get().toInt()
        versionCode = 1
        versionName = "1.0"
        testInstrumentationRunner = "androidx.test.runner.AndroidJUnitRunner"
        val apiUrl = providers.gradleProperty("dockinApiUrl").orElse("http://localhost:5000/").get()
        buildConfigField("String", "API_BASE_URL", "\"$apiUrl\"")
    }

    compileOptions {
        sourceCompatibility = JavaVersion.toVersion(libs.versions.java.get())
        targetCompatibility = JavaVersion.toVersion(libs.versions.java.get())
    }

    buildFeatures {
        compose = true
        buildConfig = true
    }

    buildTypes {
        debug {
            // Instrumenta os testes unitários da variante debug para o JaCoCo (QG-08).
            enableUnitTestCoverage = true
        }
    }

    testCoverage {
        jacocoVersion = libs.versions.jacoco.get()
    }
}

// QG-05 (Regulamento Interno v05, sec. 11.4): configuração default do Detekt, falha com qualquer
// problema. Ficam de fora os ficheiros gerados em build/ e os testes *Test.kt.
detekt {
    buildUponDefaultConfig = true
    config.setFrom(rootProject.file("config/detekt/detekt.yml"))
    source.setFrom("src/main/java", "src/main/kotlin")
}

tasks.withType<io.gitlab.arturbosch.detekt.Detekt>().configureEach {
    jvmTarget = libs.versions.java.get()
    exclude("**/build/**", "**/*Test.kt")
    reports {
        xml.required.set(true)
        html.required.set(true)
        txt.required.set(false)
        sarif.required.set(false)
        md.required.set(false)
    }
}

// QG-08 (Regulamento Interno v05, sec. 11.5 e 11.6): pelo menos 50% de linhas no código Kotlin com
// lógica (ViewModels, repositórios e mapeamento de dados e erros). Os ecrãs, os Composables, a
// navegação e o tema são verificados pelos testes de sistema (QG-07); os modelos e DTOs não têm lógica.
jacoco {
    toolVersion = libs.versions.jacoco.get()
}

val classesComLogica = fileTree(layout.buildDirectory.dir("tmp/kotlin-classes/debug")) {
    include(
        "**/*ViewModel*.class",
        "**/data/repository/**/*.class",
        "**/data/remote/mapper/**/*.class",
    )
    exclude("**/R.class", "**/R$*.class", "**/BuildConfig.*", "**/*ComposableSingletons*.*")
}
val execucaoTestesUnitarios =
    layout.buildDirectory.file("outputs/unit_test_code_coverage/debugUnitTest/testDebugUnitTest.exec")

val relatorioCobertura by tasks.registering(JacocoReport::class) {
    group = "verification"
    description = "Gera o relatório JaCoCo (XML e HTML) dos testes unitários sobre o código com lógica."
    dependsOn("testDebugUnitTest")
    classDirectories.setFrom(classesComLogica)
    sourceDirectories.setFrom("src/main/java")
    executionData.setFrom(execucaoTestesUnitarios)
    reports {
        xml.required.set(true)
        html.required.set(true)
        csv.required.set(false)
    }
}

val verificarCobertura by tasks.registering(JacocoCoverageVerification::class) {
    group = "verification"
    description = "Falha quando a cobertura de linhas do código com lógica é inferior a 50% (QG-08)."
    dependsOn(relatorioCobertura)
    classDirectories.setFrom(classesComLogica)
    sourceDirectories.setFrom("src/main/java")
    executionData.setFrom(execucaoTestesUnitarios)
    violationRules {
        rule {
            limit {
                counter = "LINE"
                value = "COVEREDRATIO"
                minimum = "0.50".toBigDecimal()
            }
        }
    }
}

// Liga o localhost:5000 do emulador ou do telemóvel (USB) à API do computador antes de cada
// build, para ninguém ter de correr "adb reverse" à mão. Sem dispositivo ligado não falha.
val adbReverse by tasks.registering(Exec::class) {
    val adb = androidComponents.sdkComponents.adb
    doFirst { commandLine(adb.get().asFile.absolutePath, "reverse", "tcp:5000", "tcp:5000") }
    isIgnoreExitValue = true
}
tasks.named("preBuild") { dependsOn(adbReverse) }

kotlin {
    compilerOptions {
        jvmTarget.set(JvmTarget.fromTarget(libs.versions.java.get()))
    }
}

dependencies {
    implementation(libs.androidx.core.ktx)
    implementation(libs.androidx.activity.compose)
    implementation(platform(libs.androidx.compose.bom))
    implementation(libs.androidx.compose.ui)
    implementation(libs.androidx.compose.material3)
    implementation(libs.androidx.compose.material.icons)
    implementation(libs.androidx.navigation.compose)
    implementation(libs.androidx.lifecycle.viewmodel.compose)
    implementation(libs.androidx.lifecycle.runtime.compose)
    implementation(libs.retrofit)
    implementation(libs.retrofit.converter.gson)
    implementation(libs.kotlinx.coroutines.android)

    testImplementation(libs.junit)
    testImplementation(libs.kotlinx.coroutines.test)
    androidTestImplementation(platform(libs.androidx.compose.bom))
    androidTestImplementation(libs.androidx.compose.ui.test.junit4)
    androidTestImplementation(libs.androidx.test.runner)
    androidTestImplementation(libs.androidx.test.junit)
    androidTestImplementation(libs.androidx.test.espresso)
    debugImplementation(libs.androidx.compose.ui.test.manifest)
}
