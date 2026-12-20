import type { CustomerTier, DocumentStatus, PaymentMethod } from '../../../lib/formatters';

export interface DrugDto {
  drugId: number;
  drugCode: string;
  barcode: string | null;
  drugName: string;
  activeIngredient: string;
  unit: string;
  listPrice: number;
  totalAvailableStock: number;
}

export interface SalesPricingTaxRulesDto {
  rxProfitMarginPercent: number;
  otcProfitMarginPercent: number;
  supplementProfitMarginPercent: number;
  cosmeticProfitMarginPercent: number;
  allowStaffManualDiscount: boolean;
  drugVatRatePercent: number;
  medicalSupplyCosmeticVatRatePercent: number;
  returnWindowDays: number;
  requireOriginalInvoiceForReturn: boolean;
  loyaltyEarnAmountPerPoint: number;
  loyaltyPointRedemptionValue: number;
  maxLoyaltyRedeemPercent: number;
}

export interface CustomerDto {
  id: number;
  customerCode: string;
  fullName: string;
  phoneNumber: string | null;
  memberTier: CustomerTier;
  loyaltyPoints: number;
  isActive: boolean;
  allergyNotes?: string | null;
  citizenId?: string | null;
  healthInsuranceNumber?: string | null;
  currentDebt?: number;
}

export interface PromotionDto {
  id: number;
  promotionCode: string;
  programName: string;
  discountType: 'Percentage' | 'FixedAmount' | number;
  discountValue: number;
  maxDiscountAmount: number | null;
  minOrderAmount: number;
  startDate: string;
  endDate: string;
  isActive: boolean;
}

export interface DiscountPreviewDto {
  strategyCode: string;
  strategyDisplayName: string;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  estimatedPoints: number;
}

export interface InvoiceDto {
  id: number;
  invoiceCode: string;
  documentDate: string;
  customerId: number | null;
  subtotal: number;
  discountAmount: number;
  totalAmount: number;
  paymentMethod: PaymentMethod;
  status: DocumentStatus;
  notes: string | null;
  items: {
    drugId: number;
    batchId: number;
    quantity: number;
    historicalUnitPrice: number;
    historicalCostPrice: number;
  }[];
}

export interface CompleteSaleResultDto {
  invoice: InvoiceDto;
  pointsEarned: number;
  previousTier: CustomerTier | null;
  currentTier: CustomerTier | null;
}

export interface CartLine {
  drugId: number;
  drugCode: string;
  drugName: string;
  activeIngredient: string;
  unit: string;
  baseUnit?: string;
  unitConversionId?: number | null;
  conversionRate?: number;
  unitPrice: number;
  basePrice?: number;
  quantity: number;
  maxStock: number;
}

export interface VietQrPayloadDto {
  qrPayload: string;
  bankBin: string;
  bankShortName: string;
  accountNumber: string;
  accountName: string;
  amount: number;
  invoiceCode: string;
  transferContent: string;
}

export interface DiscountStrategyOptionDto {
  code: string;
  displayName: string;
}

export interface CompletedReceiptState {
  result: CompleteSaleResultDto;
  customerName: string;
  customerPhone?: string;
}
