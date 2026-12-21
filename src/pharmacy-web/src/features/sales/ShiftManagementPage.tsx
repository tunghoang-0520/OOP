import { PlayCircle } from 'lucide-react';
import { OpenShiftModal } from './OpenShiftModal';
import { ActiveShiftCard } from './shifts/ActiveShiftCard';
import { CloseShiftModal, ShiftDetailModal } from './shifts/ShiftCloseAndDetailModals';
import { ShiftHistoryTable } from './shifts/ShiftHistoryTable';
import { useShiftManagement } from './shifts/useShiftManagement';

export type { CurrentWorkShiftResponse, WorkShiftDetailDto } from './shifts/shiftTypes';

/** Main page orchestrating POS work shift status, history, and handover modals. */
export function ShiftManagementPage() {
  const {
    fromDate,
    setFromDate,
    toDate,
    setToDate,
    statusFilter,
    setStatusFilter,
    keyword,
    setKeyword,
    openModalVisible,
    setOpenModalVisible,
    closeModalVisible,
    setCloseModalVisible,
    actualCashInput,
    setActualCashInput,
    closeNotesInput,
    setCloseNotesInput,
    closeError,
    selectedShift,
    setSelectedShift,
    loadingCurrent,
    loadingList,
    activeShift,
    shiftList,
    previewVariance,
    isClosingShift,
    openCloseShiftModal,
    submitCloseShift,
  } = useShiftManagement();

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center justify-between gap-3 animate-intro-reveal">
        <div>
          <h2 className="font-headline text-xl font-bold text-on-surface">
            Quản lý Ca làm việc &amp; Giao ca POS
          </h2>
          <p className="text-xs text-on-surface-variant">
            Mở ca thu ngân, theo dõi doanh thu tiền mặt/chuyển khoản và đối soát két tiền cuối ca
          </p>
        </div>
        {!loadingCurrent && !activeShift && (
          <button
            type="button"
            onClick={() => setOpenModalVisible(true)}
            className="btn-primary-gradient btn-shine h-9 px-3.5 rounded-lg text-white text-xs font-semibold inline-flex items-center gap-1.5 cursor-pointer transition-all duration-150 active:scale-[0.98] disabled:opacity-45"
          >
            <PlayCircle className="w-4 h-4" /> Mở ca làm việc mới
          </button>
        )}
      </div>

      <ActiveShiftCard
        loading={loadingCurrent}
        activeShift={activeShift}
        onOpenNewShift={() => setOpenModalVisible(true)}
        onOpenCloseShift={openCloseShiftModal}
      />

      <ShiftHistoryTable
        shifts={shiftList}
        loading={loadingList}
        fromDate={fromDate}
        toDate={toDate}
        statusFilter={statusFilter}
        keyword={keyword}
        onFromDateChange={setFromDate}
        onToDateChange={setToDate}
        onStatusFilterChange={setStatusFilter}
        onKeywordChange={setKeyword}
        onSelectShift={setSelectedShift}
      />

      <OpenShiftModal
        open={openModalVisible}
        onClose={() => setOpenModalVisible(false)}
      />

      <CloseShiftModal
        open={closeModalVisible}
        activeShift={activeShift}
        actualCashInput={actualCashInput}
        closeNotesInput={closeNotesInput}
        closeError={closeError}
        previewVariance={previewVariance}
        isSubmitting={isClosingShift}
        onClose={() => setCloseModalVisible(false)}
        onActualCashChange={setActualCashInput}
        onCloseNotesChange={setCloseNotesInput}
        onSubmit={submitCloseShift}
      />

      <ShiftDetailModal
        shift={selectedShift}
        onClose={() => setSelectedShift(null)}
      />
    </div>
  );
}
