"use client";

import { useCallback, useEffect, useState } from "react";
import { flexRender, getCoreRowModel, getPaginationRowModel, useReactTable } from "@tanstack/react-table";
import type { ColumnDef } from "@tanstack/react-table";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/shared/components/tables/table";
import { Button } from "@/shared/components/button";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/shared/components/forms/select";
import { ChevronLeftIcon, ChevronRightIcon, RefreshCwIcon, ChevronsLeftIcon, ChevronsRightIcon } from "lucide-react";

type PagedResult<T> = {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages?: number;
};

type FetchArgs = {
  page: number;
  pageSize: number;
};

type PaginatedFetcher<T> = (args: FetchArgs) => Promise<PagedResult<T>>;

export function PaginatedDataTable<T extends object>({
  searchKey = "",
  queryKey,
  fetchPage,
  columns,
  initialPageSize = 20,
  onRowClick,
}: {
  searchKey?: string;
  queryKey: (args: FetchArgs) => unknown[];
  fetchPage: PaginatedFetcher<T>;
  columns: ColumnDef<T, any>[];
  initialPageSize?: number;
  onRowClick?: (row: T) => void;
}) {
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(initialPageSize);

  const [data, setData] = useState<PagedResult<T> | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<Error | null>(null);

  const fetchData = useCallback(async () => {
    try {
      setIsLoading(true);
      const data = await fetchPage({ page, pageSize });
      setData(data);
      setIsLoading(false);
      setError(null);
    } catch (error) {
      setError(error as Error);
    }
  }, [page, pageSize, fetchPage, setData, setIsLoading, setError, queryKey, searchKey]);

  useEffect(() => {
    fetchData();
  }, [page, pageSize, searchKey]);

  const table = useReactTable<T>({
    data: data?.items ?? [],
    columns,
    getCoreRowModel: getCoreRowModel(),
    getPaginationRowModel: getPaginationRowModel(),
    manualPagination: true,
    pageCount: data ? Math.ceil(data.totalCount / Math.max(data.pageSize, 1)) : -1,
    state: {},
  });

  return (
    <div className="space-y-3">
      <div className="overflow-x-auto border rounded-md">
        <Table>
          <TableHeader>
            {table.getHeaderGroups().map((hg: any) => (
              <TableRow key={hg.id}>
                {hg.headers.map((h: any) => {
                  const headerMeta = (h.column.columnDef.meta as any) || {};
                  return (
                    <TableHead key={h.id} className={headerMeta.headerClassName}>
                      {h.isPlaceholder ? null : flexRender(h.column.columnDef.header, h.getContext())}
                    </TableHead>
                  );
                })}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {isLoading ? (
              <TableRow>
                <TableCell className="px-3 py-4 text-sm" colSpan={columns.length}>Chargement…</TableCell>
              </TableRow>
            ) : error ? (
              <TableRow>
                <TableCell className="px-3 py-4 text-sm text-red-500" colSpan={columns.length}>Erreur de chargement</TableCell>
              </TableRow>
            ) : (table.getRowModel().rows.map((row: any) => (
              <TableRow
                key={row.id}
                className={onRowClick ? "cursor-pointer" : undefined}
                onClick={onRowClick ? () => onRowClick(row.original as T) : undefined}
              >
                {row.getVisibleCells().map((cell: any) => {
                  const cellMeta = (cell.column.columnDef.meta as any) || {};
                  return (
                    <TableCell key={cell.id} className={`px-3 py-2 text-sm ${cellMeta.cellClassName || ""}`}>
                      {flexRender(cell.column.columnDef.cell, cell.getContext())}
                    </TableCell>
                  );
                })}
              </TableRow>
            )))}
          </TableBody>
        </Table>
      </div>

      {/* Pagination moderne et compacte */}
      <div className="flex items-center justify-between gap-4 px-2">
        <div className="flex items-center gap-4 text-sm text-muted-foreground">
          <span>
            <strong>{((data?.page ?? 1) - 1) * (data?.pageSize ?? pageSize) + 1}</strong>-<strong>{Math.min((data?.page ?? 1) * (data?.pageSize ?? pageSize), data?.totalCount ?? 0)}</strong> de <strong>{data?.totalCount ?? 0}</strong>
          </span>
          <Select value={String(pageSize)} onValueChange={(v: string) => { const n = parseInt(v); if (!Number.isNaN(n)) { setPageSize(n); setPage(1); } }}>
            <SelectTrigger className="w-[90px] h-8 text-xs">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {[10, 20, 50, 100].map((s) => (
                <SelectItem key={s} value={String(s)} className="text-xs">
                  {s}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <div className="flex items-center gap-1">
          {/* Première page */}
          <Button 
            variant="ghost" 
            size="sm" 
            className="h-8 w-8 p-0"
            disabled={(data?.page ?? 1) <= 1} 
            onClick={() => setPage(1)}
            title="Première page"
          >
            <ChevronsLeftIcon className="h-4 w-4" />
          </Button>
          
          {/* Page précédente */}
          <Button 
            variant="ghost" 
            size="sm" 
            className="h-8 w-8 p-0"
            disabled={(data?.page ?? 1) <= 1} 
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            title="Page précédente"
          >
            <ChevronLeftIcon className="h-4 w-4" />
          </Button>

          {/* Sélecteur de page */}
          <div className="flex items-center gap-1 mx-2">
            {(() => {
              const currentPage = data?.page ?? page;
              const totalPages = data ? Math.ceil(data.totalCount / Math.max(data.pageSize, 1)) : 1;
              const pages = [];
              
              // Calcul des pages à afficher
              let startPage = Math.max(1, currentPage - 1);
              let endPage = Math.min(totalPages, currentPage + 1);
              
              // Ajuster pour toujours afficher 3 pages si possible
              if (endPage - startPage < 2) {
                if (startPage === 1) {
                  endPage = Math.min(totalPages, startPage + 2);
                } else {
                  startPage = Math.max(1, endPage - 2);
                }
              }

              for (let i = startPage; i <= endPage; i++) {
                pages.push(
                  <Button
                    key={i}
                    variant={i === currentPage ? "default" : "ghost"}
                    size="sm"
                    className="h-8 w-8 p-0 text-xs"
                    onClick={() => setPage(i)}
                  >
                    {i}
                  </Button>
                );
              }
              
              return pages;
            })()}
          </div>

          {/* Page suivante */}
          <Button
            variant="ghost"
            size="sm"
            className="h-8 w-8 p-0"
            disabled={data ? (data.page * data.pageSize >= data.totalCount) : true}
            onClick={() => setPage((p) => p + 1)}
            title="Page suivante"
          >
            <ChevronRightIcon className="h-4 w-4" />
          </Button>

          {/* Dernière page */}
          <Button
            variant="ghost"
            size="sm"
            className="h-8 w-8 p-0"
            disabled={data ? (data.page * data.pageSize >= data.totalCount) : true}
            onClick={() => setPage(data ? Math.ceil(data.totalCount / Math.max(data.pageSize, 1)) : 1)}
            title="Dernière page"
          >
            <ChevronsRightIcon className="h-4 w-4" />
          </Button>

          {/* Bouton de rafraîchissement */}
          <div className="w-px h-4 bg-border mx-2" />
          <Button 
            variant="ghost" 
            size="sm" 
            className="h-8 w-8 p-0"
            onClick={() => fetchData()}
            title="Rafraîchir"
          >
            <RefreshCwIcon className="h-4 w-4" />
          </Button>
        </div>
      </div>
    </div>
  );
}


