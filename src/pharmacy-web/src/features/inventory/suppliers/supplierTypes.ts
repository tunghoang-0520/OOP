export interface SupplierDto {
  id: number;
  supplierCode: string;
  supplierName: string;
  contactPerson: string | null;
  paymentTermDays: number;
  taxCode: string | null;
  phoneNumber: string | null;
  email: string | null;
  address: string | null;
  currentDebt: number;
  isActive: boolean;
}
