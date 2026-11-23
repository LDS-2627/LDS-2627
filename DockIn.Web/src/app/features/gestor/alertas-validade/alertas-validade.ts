import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { AlertasService } from '../../../services/alertas';
import { BarraPesquisa } from '../../../shared/barra-pesquisa/barra-pesquisa';
import { ConsultaPaginada } from '../../../shared/consulta-paginada';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { Paginacao } from '../../../shared/paginacao/paginacao';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

// Ecrã W-GS-05 — alertas de validade (F009): os lotes expirados aparecem separados dos próximos.
@Component({
  imports: [NgTemplateOutlet, BarraPesquisa, MensagemErro, Paginacao, QuantidadeFormatada],
  selector: 'app-alertas-validade',
  styleUrl: './alertas-validade.scss',
  templateUrl: './alertas-validade.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertasValidade {
  private readonly service = inject(AlertasService);

  protected readonly consulta = new ConsultaPaginada((numeroPagina, tamanhoPagina, pesquisa) =>
    this.service.consultarValidades(numeroPagina, tamanhoPagina, pesquisa),
  );

  private readonly alertas = computed(() => this.consulta.resultado()?.itens ?? []);

  protected readonly expirados = computed(() => this.alertas().filter((a) => a.expirado));
  protected readonly proximos = computed(() => this.alertas().filter((a) => !a.expirado));

  constructor() {
    void this.consulta.irParaPagina(1);
  }
}
