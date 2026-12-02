package pt.ipp.estg.dockin.ui.theme

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable

private val coresClaras = lightColorScheme()
private val coresEscuras = darkColorScheme()

@Composable
fun DockInTheme(
    temaEscuro: Boolean = isSystemInDarkTheme(),
    content: @Composable () -> Unit,
) {
    MaterialTheme(
        colorScheme = if (temaEscuro) coresEscuras else coresClaras,
        content = content,
    )
}
