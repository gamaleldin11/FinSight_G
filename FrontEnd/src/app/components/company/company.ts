import { Component, OnInit } from '@angular/core';
import { CompanyService } from '../../services/company.service';

@Component({
  selector: 'app-company',
  templateUrl: './company.html',
  styleUrls: ['./company.css']
})
export class CompaniesComponent implements OnInit {

  companies: any[] = [];

    page = 1;
    pageSize = 5;

    totalPages = 0;
    totalCount = 0;

  showModal = false;
  isEditMode = false;

  form: any = {
    companyId: null,
    name: '',
    industry: '',
    employeeCount: 0,
    description: '',
    cashBalance: 0,
    cashThreshold: 0
  };

  constructor(private companyService: CompanyService) {}

  ngOnInit(): void {
    this.loadCompanies();
  }

  loadCompanies() {

  this.companyService
      .getCompanies(this.page, this.pageSize)
      .subscribe(res => {

          this.companies = res.data;

          this.totalPages = res.totalPages;

          this.totalCount = res.totalRecords;

      });

}

  // ✅ OPEN CREATE
  openCreateModal() {
    this.isEditMode = false;
    this.form = {
      companyId: null,
      name: '',
      industry: '',
      employeeCount: 0,
      description: '',
      cashBalance: 0,
      cashThreshold: 0
    };
    this.showModal = true;
  }

  // ✅ OPEN EDIT
  openEditModal(company: any) {
    this.isEditMode = true;

    this.form = {
      companyId: company.companyId,
      name: company.name,
      industry: company.industry,
      employeeCount: company.employeeCount,
      description: company.description,
      cashBalance: company.cashBalance,
      cashThreshold: company.cashThreshold
    };

    this.showModal = true;
  }

  // CLOSE
  closeModal() {
    this.showModal = false;
  }

  // ✅ SAVE (CREATE / UPDATE)
  saveCompany() {

    if (this.isEditMode) {

      this.companyService.updateCompany(this.form.companyId, this.form)
        .subscribe(() => {
          this.loadCompanies();   // refresh table
          this.closeModal();
        });

    } else {

      this.companyService.createCompany(this.form)
        .subscribe(() => {
          this.page = 1;
          this.loadCompanies();   // refresh table
          this.closeModal();
        });
    }
  }

  // ✅ DELETE (soft delete in backend)
  deleteCompany(id: number) {

    this.companyService.deleteCompany(id)
      .subscribe(() => {
        this.loadCompanies();   // 🔥 refresh table
      });
  }

  nextPage() {

    if (this.page < this.totalPages) {

        this.page++;

        this.loadCompanies();

    }

}

previousPage() {

    if (this.page > 1) {

        this.page--;

        this.loadCompanies();

    }

}
}