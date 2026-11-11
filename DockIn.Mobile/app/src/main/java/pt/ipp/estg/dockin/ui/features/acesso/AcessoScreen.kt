package pt.ipp.estg.dockin.ui.features.acesso

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.testTag
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.unit.dp

// Ecrã M-ACC-01 do protótipo: liga o ViewModel ao desenho do ecrã.
@Composable
fun AcessoScreen(viewModel: AcessoViewModel) {
    val estado by viewModel.estado.collectAsState()

    AcessoConteudo(
        estado = estado,
        aoAlterarIdentificacao = viewModel::alterarIdentificacao,
        aoAlterarPalavraPasse = viewModel::alterarPalavraPasse,
        aoEntrar = viewModel::autenticar,
    )
}

// Desenho do ecrã, sem lógica: recebe o estado e avisa quando o utilizador faz alguma coisa.
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun AcessoConteudo(
    estado: AcessoEstado,
    aoAlterarIdentificacao: (String) -> Unit,
    aoAlterarPalavraPasse: (String) -> Unit,
    aoEntrar: () -> Unit,
) {
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text("DockIn") },
                colors = TopAppBarDefaults.topAppBarColors(
                    containerColor = MaterialTheme.colorScheme.surfaceVariant,
                ),
            )
        },
    ) { margens ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(margens)
                .verticalScroll(rememberScrollState())
                .padding(horizontal = 16.dp, vertical = 12.dp),
        ) {
            Text("Autenticação", style = MaterialTheme.typography.bodyMedium)
            Spacer(Modifier.height(12.dp))
            Text("Acesso", style = MaterialTheme.typography.headlineSmall)
            Spacer(Modifier.height(8.dp))
            HorizontalDivider()
            Spacer(Modifier.height(32.dp))

            Column(modifier = Modifier.padding(horizontal = 8.dp)) {
                OutlinedTextField(
                    value = estado.identificacao,
                    onValueChange = aoAlterarIdentificacao,
                    label = { Text("Identificação") },
                    singleLine = true,
                    enabled = !estado.aEnviar,
                    keyboardOptions = KeyboardOptions(
                        keyboardType = KeyboardType.Email,
                        imeAction = ImeAction.Next,
                    ),
                    modifier = Modifier.fillMaxWidth().testTag("identificacao"),
                )
                Spacer(Modifier.height(16.dp))
                OutlinedTextField(
                    value = estado.palavraPasse,
                    onValueChange = aoAlterarPalavraPasse,
                    label = { Text("Palavra-passe") },
                    singleLine = true,
                    enabled = !estado.aEnviar,
                    visualTransformation = PasswordVisualTransformation(),
                    keyboardOptions = KeyboardOptions(
                        keyboardType = KeyboardType.Password,
                        imeAction = ImeAction.Done,
                    ),
                    keyboardActions = KeyboardActions(onDone = { aoEntrar() }),
                    modifier = Modifier.fillMaxWidth().testTag("palavra-passe"),
                )
                Spacer(Modifier.height(20.dp))
                Button(
                    onClick = aoEntrar,
                    enabled = !estado.aEnviar,
                    modifier = Modifier.fillMaxWidth().testTag("entrar"),
                ) {
                    Text(if (estado.aEnviar) "A entrar…" else "Entrar")
                }

                estado.mensagemErro?.let { mensagem ->
                    Spacer(Modifier.height(12.dp))
                    Text(
                        text = mensagem,
                        color = MaterialTheme.colorScheme.error,
                        modifier = Modifier.testTag("mensagem-erro"),
                    )
                }

                Spacer(Modifier.height(20.dp))
                Text(
                    "A navegação depende do perfil atribuído.",
                    style = MaterialTheme.typography.bodyMedium,
                )
            }
        }
    }
}
