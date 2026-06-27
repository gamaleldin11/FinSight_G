import { Component, OnInit } from '@angular/core';
import { DatasetService, DatasetTransaction, PaginatedResult } from '../../services/dataset.service';

@Component({
  selector: 'app-dataset-viewer',
  templateUrl: './dataset-viewer.component.html',
  styleUrls: ['./dataset-viewer.component.css']
})
export class DatasetViewerComponent implements OnInit {
  data: DatasetTransaction[] = [];
  pageNumber = 1;
  pageSize = 100;
  totalRecords = 0;
  totalPages = 0;
  isLoading = true;
  ingestMessage = '';

  constructor(private datasetService: DatasetService) {}

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.isLoading = true;
    this.datasetService.getTransactions(this.pageNumber, this.pageSize).subscribe({
      next: (res: PaginatedResult) => {
        this.data = res.data;
        this.totalRecords = res.totalRecords;
        this.totalPages = res.totalPages;
        this.isLoading = false;
      },
      error: (err) => {
        console.error('Error fetching dataset', err);
        this.isLoading = false;
      }
    });
  }

  nextPage(): void {
    if (this.pageNumber < this.totalPages) {
      this.pageNumber++;
      this.loadData();
    }
  }

  prevPage(): void {
    if (this.pageNumber > 1) {
      this.pageNumber--;
      this.loadData();
    }
  }

  startIngestion(): void {
    this.ingestMessage = 'Starting ingestion...';
    this.datasetService.ingestDataset().subscribe({
      next: (res) => {
        this.ingestMessage = res.message;
      },
      error: (err) => {
        this.ingestMessage = 'Failed to start ingestion.';
        console.error(err);
      }
    });
  }
}
