export interface ApiResponse<T> {
  success: boolean;
  message?: string;
  errorCode?: string;
  timestamp?: string;
  data?: T;
}

export interface PaginationMetadata {
  page: number;
  totalPages: number;
  pageSize: number;
  totalCount: number;
  hasNext: boolean;
  hasPrevious: boolean;
}

export interface PagedResponse<T> {
  items: T[];
  pagination: PaginationMetadata;
}
