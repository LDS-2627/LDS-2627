package pt.ipp.estg.dockin.ui.navigation

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.navigation.NavGraphBuilder
import androidx.navigation.NavHostController
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import pt.ipp.estg.dockin.data.remote.dto.PaginaStockBaixoDto
import pt.ipp.estg.dockin.data.remote.dto.PaginaValidadesDto
import pt.ipp.estg.dockin.di.Dependencias
import pt.ipp.estg.dockin.ui.features.operador.movimento.MovimentoStockScreen
import pt.ipp.estg.dockin.ui.features.operador.movimento.TipoRegisto
import pt.ipp.estg.dockin.model.Perfil
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.GestorStockViewModel
import pt.ipp.estg.dockin.ui.features.gestorstock.alertas.AlertasStockBaixoScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.alertas.AlertasValidadeScreen
import pt.ipp.estg.dockin.ui.features.gestorstock.alertas.AlertasViewModel
import pt.ipp.estg.dockin.ui.features.inventario.artigos.PesquisaArtigosScreen
import pt.ipp.estg.dockin.ui.features.inventario.artigos.PesquisaArtigosViewModel
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasScreen
import pt.ipp.estg.dockin.ui.features.inventario.stock.PesquisaExistenciasViewModel
import pt.ipp.estg.dockin.ui.features.operador.entrada.EntradaStockScreen
import pt.ipp.estg.dockin.ui.features.operador.inicio.OperadorScreen
import pt.ipp.estg.dockin.ui.features.operador.inicio.OperadorViewModel

@Composable
fun MyNavHost(
    navController: NavHostController,
    profile: Perfil,
    modifier: Modifier = Modifier,
) {
    NavHost(
        navController = navController,
        startDestination = profile.areas.first().name,
        modifier = modifier,
    ) {
        if (profile == Perfil.Operador) {
            composable(InternalRoutes.OperatorHome.name) {
                val model: OperadorViewModel = viewModel {
                    OperadorViewModel(Dependencias.inventarioRepository)
                }
                OperadorScreen(model)
            }

            composable(InternalRoutes.StockEntry.name) {
                EntradaStockScreen()
            }

            composable(InternalRoutes.StockExit.name) {
                MovimentoStockScreen(TipoRegisto.Saida)
            }

            composable(InternalRoutes.StockAdjustment.name) {
                MovimentoStockScreen(TipoRegisto.Ajuste)
            }

            composable(InternalRoutes.Stock.name) {
                val model: PesquisaExistenciasViewModel = viewModel {
                    PesquisaExistenciasViewModel(Dependencias.inventarioRepository)
                }
                PesquisaExistenciasScreen(model)
            }

            composable(InternalRoutes.Articles.name) {
                val model: PesquisaArtigosViewModel = viewModel {
                    PesquisaArtigosViewModel(Dependencias.inventarioRepository)
                }
                PesquisaArtigosScreen(model)
            }
        }

        if (profile == Perfil.GestorStock) {
            destinosGestorStock()
        }
    }
}

private fun NavGraphBuilder.destinosGestorStock() {
    composable(InternalRoutes.StockManagement.name) {
        val model: GestorStockViewModel = viewModel {
            GestorStockViewModel(Dependencias.gestorStockRepository)
        }
        GestorStockScreen(model)
    }

    composable(InternalRoutes.ExpiryAlerts.name) {
        val model: AlertasViewModel<PaginaValidadesDto> = viewModel {
            AlertasViewModel(Dependencias.alertasRepository::consultarValidades)
        }
        AlertasValidadeScreen(model)
    }

    composable(InternalRoutes.LowStockAlerts.name) {
        val model: AlertasViewModel<PaginaStockBaixoDto> = viewModel {
            AlertasViewModel(Dependencias.alertasRepository::consultarStockBaixo)
        }
        AlertasStockBaixoScreen(model)
    }
}
