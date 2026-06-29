import { ComponentFixture, TestBed } from '@angular/core/testing';

import { DatasetViewerComponent } from './dataset-viewer.component';

import { HttpClientTestingModule } from '@angular/common/http/testing';

describe('DatasetViewerComponent', () => {
  let component: DatasetViewerComponent;
  let fixture: ComponentFixture<DatasetViewerComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [DatasetViewerComponent],
      imports: [HttpClientTestingModule]
    })
    .compileComponents();
    
    fixture = TestBed.createComponent(DatasetViewerComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
