import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, Minus, Save, Search, ShieldCheck, Users } from 'lucide-react';
import { toast } from 'sonner';
import { apiGet, apiPut, ApiError } from '../../lib/apiClient';
import { translateRole, type UserRole } from '../../lib/formatters';
import { DataTable, type DataTableColumn } from '../../components/ui/DataTable';
import { StatusBadge } from '../../components/ui/StatusBadge';
import { FormErrorBanner } from '../../components/ui/FormErrorBanner';

interface UserPermissionDto {
  id: number;
  userCode: string;
  username: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
}

type PermissionTab = 'assign' | 'matrix';

interface MatrixRow {
  group: string;
  feature: string;
  admin: string | null;
  warehouseManager: string | null;
  pharmacist: string | null;
}

const RBAC_MATRIX: MatrixRow[] = [
  {
    group: 'Quản trị Hệ thống',
    feature: 'Quản lý Tài khoản (/users)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: null,
  },
  {
    group: 'Quản trị Hệ thống',
    feature: 'Phân quyền RBAC (/permissions)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: null,
  },
  {
    group: 'Quản trị Hệ thống',
    feature: 'Cấu hình Hệ thống & VietQR (/system-settings)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: null,
  },
  {
    group: 'Quản trị Hệ thống',
    feature: 'Sao lưu & Phục hồi (/backup-restore)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: null,
  },
  {
    group: 'Quản trị Hệ thống',
    feature: 'Hồ sơ cá nhân & Đổi mật khẩu',
    admin: 'Có',
    warehouseManager: 'Có',
    pharmacist: 'Có',
  },
  {
    group: 'Danh mục',
    feature: 'Danh mục Thuốc (/drugs)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: 'Xem & Tra cứu',
  },
  {
    group: 'Danh mục',
    feature: 'Nhà cung cấp (/suppliers)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: null,
  },
  {
    group: 'Danh mục',
    feature: 'Khách hàng (/customers)',
    admin: 'Toàn quyền',
    warehouseManager: 'Xem & Tra cứu',
    pharmacist: 'Toàn quyền',
  },
  {
    group: 'Danh mục',
    feature: 'Khuyến mãi (/promotions)',
    admin: 'Toàn quyền',
    warehouseManager: 'Xem',
    pharmacist: 'Xem & Áp dụng POS',
  },
  {
    group: 'Kho thuốc',
    feature: 'Quản lý Nhập kho (/imports)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: null,
  },
  {
    group: 'Kho thuốc',
    feature: 'Quản lý Lô thuốc FEFO (/batches)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: 'Xem tồn kho',
  },
  {
    group: 'Kho thuốc',
    feature: 'Kiểm kê & Xuất hủy (/disposals)',
    admin: 'Duyệt xuất hủy',
    warehouseManager: 'Kiểm kê & Lập phiếu',
    pharmacist: null,
  },
  {
    group: 'Kho thuốc',
    feature: 'Thanh toán Công nợ NCC (/debt-payments)',
    admin: 'Toàn quyền & Hủy phiếu',
    warehouseManager: 'Lập & Hoàn tất',
    pharmacist: null,
  },
  {
    group: 'Bán thuốc',
    feature: 'Bán thuốc POS (/pos)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: 'Toàn quyền',
  },
  {
    group: 'Bán thuốc',
    feature: 'Đổi trả hàng (/returns)',
    admin: 'Toàn quyền',
    warehouseManager: null,
    pharmacist: 'Toàn quyền',
  },
  {
    group: 'Báo cáo & Thống kê',
    feature: 'BC Doanh thu & Lợi nhuận (/reports/revenue)',
    admin: 'Toàn quyền & Đối soát',
    warehouseManager: null,
    pharmacist: 'Xem báo cáo',
  },
  {
    group: 'Báo cáo & Thống kê',
    feature: 'BC Tồn kho & Cận date (/reports/inventory)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: null,
  },
  {
    group: 'Báo cáo & Thống kê',
    feature: 'BC Nhập hàng & Công nợ (/reports/procurement)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: null,
  },
  {
    group: 'Báo cáo & Thống kê',
    feature: 'Dự báo nhập hàng, xả kho (/reports/forecast)',
    admin: 'Toàn quyền',
    warehouseManager: 'Toàn quyền',
    pharmacist: null,
  },
];

function MatrixCell({ value }: { value: string | null }) {
  if (!value) {
    return (
      <span className="inline-flex items-center gap-1 text-xs text-outline">
        <Minus className="w-3.5 h-3.5" />
        <span>Không</span>
      </span>
    );
  }
  return (
    <span className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded-full bg-emerald-50 text-emerald-700 border border-emerald-200 text-[11px] font-medium">
      <CheckCircle2 className="w-3 h-3 shrink-0" />
      <span>{value}</span>
    </span>
  );
}

export function PermissionManagementPage() {
  const qc = useQueryClient();

  const [activeTab, setActiveTab] = useState<PermissionTab>('assign');
  const [keyword, setKeyword] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [draftRoles, setDraftRoles] = useState<Record<number, UserRole>>({});
  const [savingUserId, setSavingUserId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const { data: users = [], isLoading } = useQuery({
    queryKey: ['users', 'permissions', keyword, roleFilter],
    queryFn: () => {
      const p = new URLSearchParams();
      if (keyword.trim()) p.set('keyword', keyword.trim());
      if (roleFilter) p.set('role', roleFilter);
      return apiGet<UserPermissionDto[]>(`/api/users?${p.toString()}`);
    },
  });

  const employees = useMemo(() => users.filter((u) => u.role !== 'Admin'), [users]);

  const roleSummary = useMemo(() => {
    const warehouseCount = employees.filter((u) => u.role === 'WarehouseManager').length;
    const pharmacistCount = employees.filter((u) => u.role === 'Pharmacist').length;
    return {
      total: employees.length,
      warehouseCount,
      pharmacistCount,
    };
  }, [employees]);

  const changeRoleMutation = useMutation({
    mutationFn: async ({ userId, role }: { userId: number; role: UserRole }) => {
      setSavingUserId(userId);
      setError(null);
      return apiPut<UserPermissionDto>(`/api/users/${userId}/role`, { role });
    },
    onSuccess: (updated) => {
      toast.success(`Đã cập nhật vai trò cho ${updated.fullName} thành ${translateRole(updated.role)}.`);
      setDraftRoles((prev) => {
        const next = { ...prev };
        delete next[updated.id];
        return next;
      });
      qc.invalidateQueries({ queryKey: ['users'] });
    },
    onError: (e) => {
      const msg = e instanceof ApiError || e instanceof Error ? e.message : 'Không thể cập nhật phân quyền.';
      setError(msg);
      toast.error(msg);
    },
    onSettled: () => {
      setSavingUserId(null);
    },
  });

  const columns: DataTableColumn<UserPermissionDto>[] = [
    {
      key: 'code',
      header: 'Mã NV',
      render: (u) => <span className="font-mono-data font-bold text-primary">{u.userCode}</span>,
    },
    {
      key: 'user',
      header: 'Tài khoản & Họ tên',
      render: (u) => (
        <div>
          <div className="font-semibold text-on-surface">{u.fullName}</div>
          <div className="font-mono-data text-[11px] text-outline">@{u.username}</div>
        </div>
      ),
    },
    {
      key: 'currentRole',
      header: 'Vai trò hiện tại',
      render: (u) => (
        <StatusBadge
          label={translateRole(u.role)}
          tone={u.role === 'WarehouseManager' ? 'mint' : 'safe'}
        />
      ),
    },
    {
      key: 'status',
      header: 'Trạng thái',
      render: (u) => <StatusBadge label={u.isActive ? 'Hoạt động' : 'Đã khóa'} tone={u.isActive ? 'safe' : 'danger'} />,
    },
    {
      key: 'assignRole',
      header: 'Gán vai trò RBAC',
      render: (u) => {
        const selectedRole = draftRoles[u.id] ?? u.role;
        const isDirty = selectedRole !== u.role;
        const isSaving = savingUserId === u.id && changeRoleMutation.isPending;

        return (
          <div className="flex items-center gap-2">
            <select
              value={selectedRole}
              disabled={isSaving}
              onChange={(e) => {
                const nextRole = e.target.value as UserRole;
                setDraftRoles((prev) => ({ ...prev, [u.id]: nextRole }));
              }}
              className="h-8 px-2.5 rounded border border-input-border bg-surface-lowest text-xs"
            >
              <option value="WarehouseManager">Thủ kho (WarehouseManager)</option>
              <option value="Pharmacist">Dược sĩ bán hàng (Pharmacist)</option>
            </select>
            <button
              type="button"
              disabled={!isDirty || isSaving}
              onClick={() => changeRoleMutation.mutate({ userId: u.id, role: selectedRole })}
              className="inline-flex items-center gap-1 h-8 px-3 rounded bg-primary hover:bg-primary-container disabled:opacity-45 disabled:cursor-not-allowed text-white text-xs font-semibold cursor-pointer transition-colors"
            >
              <Save className="w-3.5 h-3.5" />
              <span>{isSaving ? 'Đang lưu...' : 'Lưu quyền'}</span>
            </button>
          </div>
        );
      },
    },
  ];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">Phân quyền</h2>
          <p className="text-xs text-on-surface-variant mt-0.5">
            Gán vai trò RBAC cho nhân viên và tra cứu ma trận quyền truy cập theo từng phân hệ.
          </p>
        </div>
        <Link
          to="/users"
          className="inline-flex items-center gap-1.5 h-9 px-3.5 rounded-lg border border-border-hairline bg-surface-lowest hover:border-primary text-xs font-semibold text-primary transition-colors"
        >
          <Users className="w-4 h-4" />
          <span>Đi tới Quản lý Tài khoản</span>
        </Link>
      </div>

      <div className="flex items-center gap-2 border-b border-border-hairline pb-2">
        <button
          type="button"
          onClick={() => setActiveTab('assign')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-colors ${
            activeTab === 'assign'
              ? 'bg-primary text-white shadow-xs'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface'
          }`}
        >
          <ShieldCheck className="w-4 h-4" />
          <span>Phân quyền tài khoản</span>
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('matrix')}
          className={`inline-flex items-center gap-1.5 h-9 px-4 rounded-lg text-xs font-semibold cursor-pointer transition-colors ${
            activeTab === 'matrix'
              ? 'bg-primary text-white shadow-xs'
              : 'bg-surface-low text-on-surface-variant hover:text-on-surface'
          }`}
        >
          <CheckCircle2 className="w-4 h-4" />
          <span>Ma trận phân quyền RBAC</span>
        </button>
      </div>

      {activeTab === 'assign' ? (
        <div className="space-y-4">
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Tổng nhân viên phân quyền</div>
              <div className="font-mono-data text-2xl font-bold text-on-surface mt-1">{roleSummary.total}</div>
            </div>
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Thủ kho (WarehouseManager)</div>
              <div className="font-mono-data text-2xl font-bold text-primary mt-1">{roleSummary.warehouseCount}</div>
            </div>
            <div className="rounded-xl border border-border-hairline bg-surface-lowest p-3.5">
              <div className="text-[11px] font-semibold text-outline uppercase">Dược sĩ bán hàng (Pharmacist)</div>
              <div className="font-mono-data text-2xl font-bold text-tertiary mt-1">{roleSummary.pharmacistCount}</div>
            </div>
          </div>

          <div className="bg-surface-low p-3.5 rounded-xl border border-border-hairline flex flex-wrap gap-3">
            <div className="relative flex-1 min-w-[220px]">
              <Search className="w-4 h-4 text-outline absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={keyword}
                onChange={(e) => setKeyword(e.target.value)}
                placeholder="Tìm mã NV, username, họ tên..."
                className="w-full h-9 pl-9 pr-3 bg-surface-lowest border border-input-border rounded-md text-xs"
              />
            </div>
            <select
              value={roleFilter}
              onChange={(e) => setRoleFilter(e.target.value)}
              className="h-9 px-3 bg-surface-lowest border border-input-border rounded-md text-xs"
            >
              <option value="">Tất cả vai trò nhân viên</option>
              <option value="WarehouseManager">Thủ kho (WarehouseManager)</option>
              <option value="Pharmacist">Dược sĩ bán hàng (Pharmacist)</option>
            </select>
          </div>

          <FormErrorBanner message={error} />

          <DataTable
            columns={columns}
            data={employees}
            rowKey={(u) => u.id}
            loading={isLoading}
          />
        </div>
      ) : (
        <div className="bg-surface-lowest rounded-xl border border-border-hairline shadow-clinical overflow-hidden">
          <div className="px-4 py-3 border-b border-border-hairline bg-surface-low/60 flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 className="font-headline text-sm font-bold text-on-surface">Ma trận phân quyền RBAC theo vai trò</h3>
              <p className="text-[11px] text-on-surface-variant">
                Đồng bộ trực tiếp với cổng kiểm tra quyền RoleGuard (Backend) và RoleRouteGuard (Frontend).
              </p>
            </div>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-border-hairline bg-surface-low text-[11px] font-bold uppercase text-on-surface-variant">
                  <th className="py-2.5 px-4">Nhóm chức năng</th>
                  <th className="py-2.5 px-4">Chức năng / Màn hình</th>
                  <th className="py-2.5 px-4">Quản trị viên (Admin)</th>
                  <th className="py-2.5 px-4">Thủ kho (WarehouseManager)</th>
                  <th className="py-2.5 px-4">Dược sĩ (Pharmacist)</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border-hairline text-xs">
                {RBAC_MATRIX.map((row) => (
                  <tr key={`${row.group}-${row.feature}`} className="hover:bg-surface-low/40">
                    <td className="py-2.5 px-4 font-semibold text-on-surface-variant">{row.group}</td>
                    <td className="py-2.5 px-4 font-medium text-on-surface">{row.feature}</td>
                    <td className="py-2.5 px-4"><MatrixCell value={row.admin} /></td>
                    <td className="py-2.5 px-4"><MatrixCell value={row.warehouseManager} /></td>
                    <td className="py-2.5 px-4"><MatrixCell value={row.pharmacist} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
