import { ComponentFixture, TestBed } from '@angular/core/testing';
import { InicioGestor } from './inicio-gestor';

describe('InicioGestor', () => {
  let component: InicioGestor;
  let fixture: ComponentFixture<InicioGestor>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InicioGestor],
    }).compileComponents();

    fixture = TestBed.createComponent(InicioGestor);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
