package pt.ipp.estg.dockin.data.remote.retrofit

import pt.ipp.estg.dockin.BuildConfig
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

// Instância única do Retrofit; a URL vem do Gradle (dockinApiUrl), ver README.
object RetrofitHelper {
    private val retrofit: Retrofit by lazy {
        Retrofit.Builder()
            .baseUrl(BuildConfig.API_BASE_URL)
            .addConverterFactory(GsonConverterFactory.create())
            .build()
    }
    // Pesquisa de inventário do Operador (I065).
    val inventarioApi: InventarioApi by lazy { retrofit.create(InventarioApi::class.java) }
    val api: AuthApi by lazy { retrofit.create(AuthApi::class.java) }
    val gestorStockApi: GestorStockApi by lazy { retrofit.create(GestorStockApi::class.java) }
    val alertasApi: AlertasApi by lazy { retrofit.create(AlertasApi::class.java) }
    // Entradas de stock do Operador (I059); partilha a mesma instância do Retrofit e a mesma URL da API.
    val movimentosApi: MovimentosApi by lazy { retrofit.create(MovimentosApi::class.java) }
}
