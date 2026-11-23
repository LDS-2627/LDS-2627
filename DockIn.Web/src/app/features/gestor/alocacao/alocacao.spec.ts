import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Alocacao } from './alocacao';

describe('Alocacao', () => {
  let component: Alocacao;
  let fixture: ComponentFixture<Alocacao>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Alocacao],
    }).compileComponents();

    fixture = TestBed.createComponent(Alocacao);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
