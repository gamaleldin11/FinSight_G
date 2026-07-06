import { Component, OnInit, OnDestroy } from '@angular/core';
import { Subscription } from 'rxjs';
import { UserService } from '../../services/user.service';
import { CompanyService } from '../../services/company.service';
import { ThemeService } from '../../services/theme.service';
import { SignalrService } from '../../services/signalr.service';

@Component({
  selector: 'app-users',
  templateUrl: './user.html',
  styleUrls: ['./user.css']
})
export class UsersComponent implements OnInit, OnDestroy {
  private userUpdateSub?: Subscription;

  // ==========================
  // DATA
  // ==========================
  users: any[] = [];
  companies: any[] = [];

  // ==========================
  // PAGINATION
  // ==========================
  currentPage = 1;
  pageSize = 5;
  totalCount = 0;
  totalPages = 0;

  // ==========================
  // MODAL
  // ==========================
  showModal = false;
  isEditMode = false;

  // ==========================
  // FORM
  // ==========================
  form: any = {
    id: '',
    fullName: '',
    userName: '',
    email: '',
    password: '',
    role: '',
    companyId: null
  };

  constructor(
    private userService: UserService,
    private companyService: CompanyService,
    private themeService: ThemeService,
    private signalrService: SignalrService
  ) { }

  ngOnInit(): void {
    this.loadUsers();
    this.loadCompanies();
    
    this.userUpdateSub = this.signalrService.userUpdate$.subscribe(() => {
        this.loadUsers();
    });
  }

  ngOnDestroy(): void {
    if (this.userUpdateSub) {
      this.userUpdateSub.unsubscribe();
    }
  }

  // =====================================
  // LOAD USERS
  // =====================================
  loadUsers() {

    this.userService
      .getUsers(this.currentPage, this.pageSize)
      .subscribe({

        next: (response) => {

            this.users = response.data;
            this.totalCount = response.totalRecords;
            this.currentPage = response.pageNumber;
            this.pageSize = response.pageSize;
            this.totalPages = response.totalPages;

        },

        error: (err) => {
          console.error(err);
        }

      });

  }

// =====================================
// LOAD COMPANIES
// =====================================
loadCompanies() {

  this.companyService.getCompanies(1, 1000).subscribe({

    next: (response) => {

      this.companies = response.data;

    },

    error: (err) => {

      console.error(err);

    }

  });

}

  // =====================================
  // OPEN CREATE
  // =====================================
  openCreateModal() {

    this.isEditMode = false;

    this.form = {

      id: '',

      fullName: '',

      userName: '',

      email: '',

      password: '',

      role: '',

      companyId: null

    };

    this.showModal = true;

  }

  // =====================================
  // OPEN EDIT
  // =====================================
  openEditModal(user: any) {

    this.isEditMode = true;

    this.form = {

      id: user.id,

      fullName: user.fullName,

      userName: user.userName,

      email: user.email,

      password: '',

      role: user.role,

      companyId: user.companyId

    };

    this.showModal = true;

  }

  // =====================================
  // CLOSE MODAL
  // =====================================
  closeModal() {

    this.showModal = false;

  }

  // =====================================
  // SAVE USER
  // =====================================
  saveUser() {

    if (this.isEditMode) {

      this.userService
        .updateUser(this.form.id, this.form)
        .subscribe({

          next: () => {

            this.loadUsers();

            this.closeModal();

          },

          error: (err) => {

            console.error(err);

          }

        });

    }
    else {

      this.userService
        .createUser(this.form)
        .subscribe({

          next: () => {
            this.currentPage = 1;

            this.loadUsers();

            this.closeModal();

          },

          error: (err) => {

            console.error(err);

          }

        });

    }

  }

  // =====================================
  // DELETE USER
  // =====================================
  deleteUser(id: string) {

    if (!confirm('Delete this user?'))
      return;

    this.userService
      .deleteUser(id)
      .subscribe({

        next: () => {

          if (this.users.length === 1 && this.currentPage > 1) {
                this.currentPage--;
            }

            this.loadUsers();

        },

        error: (err) => {

          console.error(err);

        }

      });

  }

  // =====================================
  // NEXT PAGE
  // =====================================
  nextPage() {

    if (this.currentPage < this.totalPages) {

      this.currentPage++;

      this.loadUsers();

    }

  }

  // =====================================
  // PREVIOUS PAGE
  // =====================================
  previousPage() {

    if (this.currentPage > 1) {

      this.currentPage--;

      this.loadUsers();

    }

  }

}