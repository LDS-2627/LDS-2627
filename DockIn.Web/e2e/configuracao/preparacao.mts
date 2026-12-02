// Corre uma vez antes de todos os testes de sistema: confirma que a aplicação está a correr
// e garante que as contas e os dados de teste existem.
import { BASE_API, BASE_WEB } from './ambiente.mts';
import { semear } from './seed.mts';
import { semearLicitacoes } from './seed-licitacoes.mts';

async function responde(endereco: string): Promise<boolean> {
  try {
    await fetch(endereco);
    return true;
  } catch {
    return false;
  }
}

export default async function preparar(): Promise<void> {
  if (!(await responde(`${BASE_API}/auth/me`))) {
    throw new Error(
      `A API não responde em ${BASE_API}. Arrancar o backend antes dos testes ` +
        '(dotnet run --project src/DockIn.Api --no-launch-profile --urls http://localhost:5000).',
    );
  }

  if (!(await responde(`${BASE_WEB}/login`))) {
    throw new Error(
      `A Web não responde em ${BASE_WEB}. Arrancar o frontend antes dos testes (npm start).`,
    );
  }

  await semear();
  await semearLicitacoes();
}
