import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  CASAS_DECIMAIS,
  DadosArtigo,
  eUnidadeMedida,
  UNIDADES_MEDIDA,
  UnidadeMedida,
} from '../../../../models/catalogo';
import { ErroApi, paraErroApi } from '../../../../models/erro-api';
import { Artigo } from '../../../../models/inventario';
import { CatalogoService } from '../../../../services/catalogo';
import { MensagemErro } from '../../../../shared/mensagem-erro/mensagem-erro';
import { validarQuantidade } from '../../../../shared/politica-quantidade';
import { formatarQuantidade } from '../../../../shared/quantidade-formatada';

// Criação e edição de um artigo do catálogo (F004, ecrã W-ADM-07), aberto a partir de W-ADM-06.
// A unidade e a exigência de validade começam por escolher: não há valores por omissão.
@Component({
  imports: [FormsModule, MensagemErro],
  selector: 'app-formulario-artigo',
  styleUrl: './formulario-artigo.scss',
  templateUrl: './formulario-artigo.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FormularioArtigo implements OnInit {
  private readonly service = inject(CatalogoService);

  // Sem artigo, o formulário cria um novo; com artigo, edita esse.
  readonly artigo = input<Artigo | null>(null);

  // Só é emitido depois de a API confirmar a gravação.
  readonly guardado = output<Artigo>();
  readonly cancelado = output<void>();

  protected readonly unidades = UNIDADES_MEDIDA;

  protected readonly nome = signal('');
  protected readonly descricao = signal('');
  protected readonly unidade = signal<UnidadeMedida | ''>('');
  protected readonly requerValidade = signal<boolean | null>(null);
  protected readonly nivelMinimo = signal('');

  protected readonly aSubmeter = signal(false);
  protected readonly erro = signal<ErroApi | null>(null);

  protected readonly titulo = computed(() => (this.artigo() ? 'Editar artigo' : 'Criar artigo'));

  protected readonly casasDecimais = computed(() => {
    const unidade = this.unidade();
    return unidade ? CASAS_DECIMAIS[unidade] : null;
  });

  // Só valida depois de haver unidade e valor: um campo ainda por preencher não é um erro.
  private readonly validacaoMinimo = computed(() => {
    const unidade = this.unidade();
    const texto = this.nivelMinimo();
    return unidade && texto.trim() ? validarQuantidade(texto, unidade) : null;
  });

  protected readonly erroMinimo = computed(() => {
    const validacao = this.validacaoMinimo();
    return validacao?.valida === false ? validacao.mensagem : null;
  });

  // Dados prontos a enviar, ou null enquanto o formulário estiver incompleto ou inválido.
  private readonly dados = computed<DadosArtigo | null>(() => {
    const nome = this.nome().trim();
    const unidade = this.unidade();
    const requerValidade = this.requerValidade();
    const validacao = this.validacaoMinimo();

    if (!nome || !unidade || requerValidade === null || !validacao?.valida) {
      return null;
    }

    // A API recusa uma descrição só com espaços: descrição vazia vai como null.
    return {
      nome,
      descricao: this.descricao().trim() || null,
      unidade,
      requerValidade,
      nivelMinimoStock: validacao.quantidade,
    };
  });

  protected readonly podeGuardar = computed(() => this.dados() !== null && !this.aSubmeter());

  ngOnInit(): void {
    const artigo = this.artigo();
    if (!artigo) {
      return;
    }

    this.nome.set(artigo.nome);
    this.descricao.set(artigo.descricao ?? '');
    this.unidade.set(eUnidadeMedida(artigo.unidade) ? artigo.unidade : '');
    this.requerValidade.set(artigo.requerValidade);
    this.nivelMinimo.set(formatarQuantidade(artigo.nivelMinimoStock, artigo.unidade));
  }

  protected async guardar(): Promise<void> {
    const dados = this.dados();
    if (dados === null || this.aSubmeter()) {
      return;
    }

    this.erro.set(null);
    this.aSubmeter.set(true);

    try {
      const artigo = this.artigo();
      const resultado = artigo
        ? await this.service.atualizarArtigo(artigo.id, dados)
        : await this.service.criarArtigo(dados);
      this.guardado.emit(resultado);
    } catch (erro) {
      // Inclui as recusas de regra de negócio (ex.: UNIDADE_EM_USO): mostra a mensagem da API.
      this.erro.set(paraErroApi(erro));
    } finally {
      this.aSubmeter.set(false);
    }
  }
}
