import { Injectable } from '@angular/core';

import { HttpClient } from '@angular/common/http';

import { Observable } from 'rxjs';

import { AdminDashboard } from '../Models/admin-dashboard';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn:'root'
})
export class AdminService {

  private api=`${environment.apiUrl}/admin`;

  constructor(private http:HttpClient){}

  getDashboard():Observable<AdminDashboard>{

      return this.http.get<AdminDashboard>(`${this.api}/dashboard`);
  }

}