import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AlertasService } from '../../../services/alertas';
import { BarraPesquisa } from '../../../shared/barra-pesquisa/barra-pesquisa';
import { ConsultaPaginada } from '../../../shared/consulta-paginada';
import { MensagemErro } from '../../../shared/mensagem-erro/mensagem-erro';
import { Paginacao } from '../../../shared/paginacao/paginacao';
import { QuantidadeFormatada } from '../../../shared/quantidade-formatada';

// Ecrã W-GS-06 — alertas de stock baixo (F010): um alerta por artigo, com o total e o mínimo.
@Component({
  imports: [BarraPesquisa, MensagemErro, Paginacao, QuantidadeFormatada],
  selector: 'app-alertas-stock-baixo',
  styleUrl: './alertas-stock-baixo.scss',
  templateUrl: './alertas-stock-baixo.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AlertasStockBaixo {
  private readonly service = inject(AlertasService);

  protected readonly consulta = new ConsultaPaginada((numeroPagina, tamanhoPagina, pesquisa) =>
    this.service.consultarStockBaixo(numeroPagina, tamanhoPagina, pesquisa),
  );

  constructor() {
    void this.consulta.irParaPagina(1);
  }
}
