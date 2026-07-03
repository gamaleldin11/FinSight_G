export interface AdminDashboard {

  totalCompanies: number;
  totalUsers: number;

  totalRevenue: number;
  totalExpenses: number;

  admins: number;
  owners: number;
  accountants: number;

  revenueExpense: RevenueExpense[];

  recentCompanies: RecentCompany[];
  recentUsers: RecentUser[];
}

export interface RevenueExpense {
  day: string;
  revenue: number;
  expense: number;
}

export interface RecentCompany {
  id: number;
  name: string;
  usersCount: number;
  createdAt: Date;
}

export interface RecentUser {
  id: string;
  name: string;
  email: string;
  role: string;
  company: string;
}