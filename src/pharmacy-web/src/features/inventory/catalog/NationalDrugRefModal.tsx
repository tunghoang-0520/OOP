import { Search } from 'lucide-react';
import { formatVnd } from '../../../lib/formatters';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import type { NationalDrugReferenceDto } from './catalogTypes';

interface NationalDrugRefModalProps {
  open: boolean;
  onClose: () => void;
  keyword: string;
  onKeywordChange: (val: string) => void;
  isSearching: boolean;
  results: NationalDrugReferenceDto[];
  onSelect: (item: NationalDrugReferenceDto) => void;
}

export function NationalDrugRefModal({
  open,
  onClose,
  keyword,
  onKeywordChange,
  isSearching,
  results,
  onSelect,
}: NationalDrugRefModalProps) {
  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Tra cứu kho thuốc Dược Quốc Gia (GPP)"
      subtitle="Chọn một thuốc chuẩn để tự động điền toàn bộ thông tin chung và GPP trong 1 cú nhấp"
      maxWidthClass="max-w-3xl"
    >
      <div className="space-y-3">
        <div className="relative">
          <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={keyword}
            onChange={(e) => onKeywordChange(e.target.value)}
            placeholder="Tìm theo tên thuốc, hoạt chất, mã DQG, số đăng ký, hãng SX..."
            className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs outline-none focus:border-primary"
            autoFocus
          />
        </div>

        <div className="border border-border-hairline rounded-lg divide-y divide-border-hairline max-h-96 overflow-y-auto">
          {isSearching ? (
            <div className="p-6 text-center text-xs text-outline">Đang tra cứu kho thuốc QG...</div>
          ) : results.length === 0 ? (
            <div className="p-6 text-center text-xs text-outline">Không tìm thấy thuốc phù hợp trong kho tham chiếu.</div>
          ) : (
            results.map((item) => (
              <button
                key={item.nationalDrugCode}
                type="button"
                onClick={() => onSelect(item)}
                className="w-full text-left px-3.5 py-2.5 hover:bg-surface-low/80 transition-colors cursor-pointer flex items-start justify-between gap-3"
              >
                <div className="space-y-0.5">
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="font-semibold text-xs text-on-surface">{item.drugName}</span>
                    <span className="font-mono-data text-[10px] px-1.5 py-0.5 rounded bg-surface-container text-primary font-semibold">
                      {item.nationalDrugCode}
                    </span>
                    <span className="font-mono-data text-[10px] text-outline">SĐK: {item.registrationNumber}</span>
                    <StatusBadge
                      label={item.isPrescriptionDrug ? 'Thuốc kê đơn' : 'Không kê đơn'}
                      tone={item.isPrescriptionDrug ? 'warning' : 'mint'}
                    />
                  </div>
                  <div className="text-[11px] text-on-surface-variant">
                    {item.activeIngredient} • {item.dosageForm} ({item.concentration})
                  </div>
                  <div className="text-[11px] text-outline">
                    NSX: {item.manufacturer} ({item.countryOfOrigin})
                  </div>
                </div>
                <div className="text-right shrink-0">
                  <div className="font-mono-data text-xs font-bold text-primary">{formatVnd(item.listPrice)}</div>
                  <div className="text-[11px] text-outline">ĐVT: {item.unit}</div>
                  <div className="text-[10px] font-semibold text-primary mt-1">Chọn điền →</div>
                </div>
              </button>
            ))
          )}
        </div>
      </div>
    </Modal>
  );
}
