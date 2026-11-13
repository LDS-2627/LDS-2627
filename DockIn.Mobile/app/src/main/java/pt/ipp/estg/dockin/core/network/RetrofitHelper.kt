package pt.ipp.estg.dockin.core.network

import pt.ipp.estg.dockin.BuildConfig
import retrofit2.Retrofit
import retrofit2.converter.gson.GsonConverterFactory

// Instância única do Retrofit; a URL vem do Gradle (dockinApiUrl), ver README.
object RetrofitHelper {
    val api: DockInApi by lazy {
        Retrofit.Builder()
            .baseUrl(BuildConfig.API_BASE_URL)
            .addConverterFactory(GsonConverterFactory.create())
            .build()
            .create(DockInApi::class.java)
    }
}
