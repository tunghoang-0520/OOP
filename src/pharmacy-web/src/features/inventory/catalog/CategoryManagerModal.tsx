import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiPatch, apiPost, apiPut, ApiError } from '../../../lib/apiClient';
import { Modal } from '../../../components/ui/Modal';
import { StatusBadge } from '../../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../../components/ui/FormErrorBanner';

export interface DrugCategoryDto {
  id: number;
  groupCode: string;
  groupName: string;
  description: string | null;
  isActive: boolean;
}

export function CategoryManagerModal({
  open,
  onClose,
  categories,
}: {
  open: boolean;
  onClose: () => void;
  categories: DrugCategoryDto[];
}) {
  const qc = useQueryClient();
  const [editId, setEditId] = useState<number | null>(null);
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [desc, setDesc] = useState('');
  const [err, setErr] = useState<string | null>(null);

  const reset = () => {
    setEditId(null);
    setCode('');
    setName('');
    setDesc('');
    setErr(null);
  };

  const saveCat = useMutation({
    mutationFn: async () => {
      if (!editId && !code.trim()) throw new Error('Mã nhóm không được để trống.');
      if (!name.trim()) throw new Error('Tên nhóm không được để trống.');
      if (editId) {
        await apiPut(`/api/catalog/categories/${editId}`, { groupName: name.trim(), description: desc.trim() || null });
      } else {
        await apiPost('/api/catalog/categories', { groupCode: code.trim(), groupName: name.trim(), description: desc.trim() || null });
      }
    },
    onSuccess: () => {
      toast.success(editId ? 'Cập nhật nhóm thuốc thành công.' : 'Thêm nhóm thuốc mới thành công.');
      qc.invalidateQueries({ queryKey: ['catalog-categories'] });
      reset();
    },
    onError: (e) => setErr(e instanceof ApiError || e instanceof Error ? e.message : 'Lỗi lưu nhóm thuốc.'),
  });

  const toggleCat = useMutation({
    mutationFn: (c: DrugCategoryDto) =>
      apiPatch(`/api/catalog/categories/${c.id}/active`, { isActive: !c.isActive }),
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái nhóm thuốc.');
      qc.invalidateQueries({ queryKey: ['catalog-categories'] });
    },
    onError: (e) => toast.error(e instanceof ApiError ? e.message : 'Không thể đổi trạng thái.'),
  });

  return (
    <Modal
      open={open}
      onClose={onClose}
      title="Quản lý Nhóm thuốc"
      subtitle="Thêm mới, chỉnh sửa hoặc khóa/mở khóa nhóm điều trị."
      maxWidthClass="max-w-2xl"
    >
      <div className="space-y-4">
        <FormErrorBanner message={err} />

        <div className="grid grid-cols-1 sm:grid-cols-12 gap-2 items-end bg-surface-low p-3 rounded-lg">
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mã nhóm</label>
            <input
              type="text"
              disabled={Boolean(editId)}
              value={code}
              onChange={(e) => setCode(e.target.value)}
              placeholder="NH07"
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs font-mono-data bg-surface-lowest disabled:bg-surface-container"
            />
          </div>
          <div className="sm:col-span-4">
            <label className="block text-[11px] font-semibold mb-1">Tên nhóm *</label>
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-3">
            <label className="block text-[11px] font-semibold mb-1">Mô tả</label>
            <input
              type="text"
              value={desc}
              onChange={(e) => setDesc(e.target.value)}
              className="w-full h-8 px-2.5 rounded border border-input-border text-xs bg-surface-lowest"
            />
          </div>
          <div className="sm:col-span-2 flex gap-1">
            <button
              type="button"
              onClick={() => saveCat.mutate()}
              className="flex-1 h-8 rounded bg-primary text-white text-xs font-semibold cursor-pointer"
            >
              {editId ? 'Lưu' : 'Thêm'}
            </button>
            {editId && (
              <button type="button" onClick={reset} className="px-2 h-8 rounded border border-input-border text-xs cursor-pointer">
                Hủy
              </button>
            )}
          </div>
        </div>

        <div className="divide-y divide-surface-container border border-border-hairline rounded-lg overflow-hidden">
          {categories.map((c) => (
            <div key={c.id} className="px-3.5 py-2.5 flex items-center justify-between gap-2 text-xs bg-surface-lowest hover:bg-surface-low/50">
              <div>
                <span className="font-mono-data font-bold text-primary mr-2">{c.groupCode}</span>
                <span className="font-semibold text-on-surface">{c.groupName}</span>
                {c.description && <span className="text-outline ml-2">— {c.description}</span>}
              </div>
              <div className="flex items-center gap-2 shrink-0">
                <StatusBadge label={c.isActive ? 'Hoạt động' : 'Đã khóa'} tone={c.isActive ? 'safe' : 'neutral'} />
                <button
                  type="button"
                  onClick={() => {
                    setEditId(c.id);
                    setCode(c.groupCode);
                    setName(c.groupName);
                    setDesc(c.description || '');
                  }}
                  className="text-primary font-semibold hover:underline cursor-pointer"
                >
                  Sửa
                </button>
                <button
                  type="button"
                  onClick={() => toggleCat.mutate(c)}
                  className="text-on-surface-variant font-semibold hover:underline cursor-pointer"
                >
                  {c.isActive ? 'Khóa' : 'Mở'}
                </button>
              </div>
            </div>
          ))}
        </div>
      </div>
    </Modal>
  );
}
