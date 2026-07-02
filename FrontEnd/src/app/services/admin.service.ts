import { Injectable } from '@angular/core';

import { HttpClient } from '@angular/common/http';

import { Observable } from 'rxjs';

import { AdminDashboard } from '../Models/admin-dashboard';

@Injectable({
  providedIn:'root'
})
export class AdminService {

  private api="https://localhost:7124/api/admin";

  constructor(private http:HttpClient){}

  getDashboard():Observable<AdminDashboard>{

      return this.http.get<AdminDashboard>(`${this.api}/dashboard`);
  }

}