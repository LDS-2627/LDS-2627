import {ExistenciaLocalizacao} from './inventario';
import {Id} from './tipos-api';

export interface AlocacaoStock {
  loteId: Id,
  origem: ExistenciaAlocadaDTO,
  destino: ExistenciaAlocadaDTO
}

export interface ExistenciaAlocadaDTO {
  localizacaoId: string,
  quantidade: string,
  versao: string
}
