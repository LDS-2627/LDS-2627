package pt.ipp.estg.dockin

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import pt.ipp.estg.dockin.ui.HomeScreen
import pt.ipp.estg.dockin.ui.theme.DockInTheme

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            DockInTheme {
                HomeScreen()
            }
        }
    }
}
