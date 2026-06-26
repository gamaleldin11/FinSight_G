import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { TokenService } from './token.service';
import { RouterTestingModule } from '@angular/router/testing';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, RouterTestingModule],
      providers: [AuthService, TokenService]
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should handle login and store token', () => {
    const dummyAuthResponse = { token: 'fake-jwt-token', message: 'Success' };

    service.login({ userName: 'testUser', password: 'password' }).subscribe(res => {
      expect(res.token).toEqual('fake-jwt-token');
    });

    const req = httpMock.expectOne('/api/Account/Login');
    expect(req.request.method).toBe('POST');
    req.flush(dummyAuthResponse);
  });
});
