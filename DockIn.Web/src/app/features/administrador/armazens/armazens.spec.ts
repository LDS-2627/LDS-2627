import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Armazens } from './armazens';

describe('Armazens', () => {
  let fixture: ComponentFixture<Armazens>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Armazens],
    }).compileComponents();

    fixture = TestBed.createComponent(Armazens);
    await fixture.whenStable();
  });

  it('mostra o título do ecrã W-ADM-03', () => {
    const pagina = fixture.nativeElement as HTMLElement;

    expect(pagina.querySelector('h2')?.textContent).toContain('Armazéns e localizações');
  });
});
