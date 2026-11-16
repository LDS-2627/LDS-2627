import { ChangeDetectionStrategy, Component } from '@angular/core';

// Ecrã W-ADM-03 — Armazéns e localizações (protótipo de baixa fidelidade m2 v01, secção 3.2).
// I060 trata os armazéns (F002); as localizações entram na I062 (F003).
@Component({
  imports: [],
  selector: 'app-armazens',
  styleUrl: './armazens.scss',
  templateUrl: './armazens.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Armazens {}
