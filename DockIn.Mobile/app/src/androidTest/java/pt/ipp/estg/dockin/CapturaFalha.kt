package pt.ipp.estg.dockin

import android.graphics.Bitmap
import android.util.Log
import androidx.test.platform.app.InstrumentationRegistry
import org.junit.rules.TestWatcher
import org.junit.runner.Description
import java.io.File

class CapturaFalha : TestWatcher() {
    override fun failed(erro: Throwable, descricao: Description) {
        try {
            val instrumentacao = InstrumentationRegistry.getInstrumentation()
            val pasta = File(instrumentacao.targetContext.getExternalFilesDir(null), "testes-falhas")

            pasta.mkdirs()

            val nome = descricao.methodName.replace(Regex("[^a-zA-Z0-9_-]"), "_")
            val captura = instrumentacao.uiAutomation.takeScreenshot()

            File(pasta, "$nome.png").outputStream().use { captura.compress(Bitmap.CompressFormat.PNG, 100, it) }
            captura.recycle()

        } catch (falhaCaptura: Exception) {
            Log.w("DockInTestes", "Não foi possível guardar a captura da falha.", falhaCaptura)
        }
    }
}
