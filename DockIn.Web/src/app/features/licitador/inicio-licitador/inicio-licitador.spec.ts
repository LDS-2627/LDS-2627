import { ComponentFixture, TestBed } from '@angular/core/testing';
import { InicioLicitador } from './inicio-licitador';

describe('InicioLicitador', () => {
  let component: InicioLicitador;
  let fixture: ComponentFixture<InicioLicitador>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InicioLicitador],
    }).compileComponents();

    fixture = TestBed.createComponent(InicioLicitador);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
