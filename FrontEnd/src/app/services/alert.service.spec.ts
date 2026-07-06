import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { AlertService } from './alert.service';

describe('AlertService', () => {
  let service: AlertService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [AlertService]
    });
    service = TestBed.inject(AlertService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should fetch alerts', () => {
    const dummyApiResponse = [{
      id: 1,
      message: 'Test Alert',
      severity: 'Critical',
      recommendation: 'Do something',
      isRead: false,
      createdAt: '2026-06-25T12:00:00Z',
      detectedAgo: '1 day ago'
    }];

    service.getAllAlerts().subscribe(alerts => {
      expect(alerts.length).toBe(1);
      expect(alerts[0].severity).toBe('critical');
      expect(alerts[0].message).toBe('Test Alert');
    });

    const req = httpMock.expectOne('/api/alerts');
    expect(req.request.method).toBe('GET');
    req.flush(dummyApiResponse);
  });
});
