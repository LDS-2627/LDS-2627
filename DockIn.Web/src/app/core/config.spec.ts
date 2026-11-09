import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Config } from './config';

describe('Config', () => {
  let config: Config;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    config = TestBed.inject(Config);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lê a apiBaseUrl de config.json e retira a barra final', async () => {
    const carregamento = config.carregar();
    http.expectOne('config.json').flush({ apiBaseUrl: 'https://api.dockin.local/' });
    await carregamento;

    expect(config.apiBaseUrl).toBe('https://api.dockin.local');
  });

  it('recusa um config.json sem apiBaseUrl', async () => {
    const carregamento = config.carregar();
    http.expectOne('config.json').flush({});

    await expect(carregamento).rejects.toThrow('apiBaseUrl');
  });
});
