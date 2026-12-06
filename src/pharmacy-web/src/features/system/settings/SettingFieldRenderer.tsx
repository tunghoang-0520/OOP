import { KeyRound, Trash2 } from 'lucide-react';
import {
  formatPresetLabel,
  PRESET_OPTIONS,
  SELECT_OPTION_LABELS,
  TEXT_PRESET_OPTIONS,
  type SystemSettingItemDto,
} from './settingsMetadata';

interface SettingFieldRendererProps {
  item: SystemSettingItemDto;
  labelText: string;
  currentInput: string;
  isClearingThisSecret: boolean;
  onUpdateField: (key: string, value: string) => void;
  onToggleBoolean: (key: string) => void;
  onUpdateSecret: (key: string, value: string) => void;
  onMarkClearSecret: (key: string) => void;
}

export function SettingFieldRenderer({
  item,
  labelText,
  currentInput,
  isClearingThisSecret,
  onUpdateField,
  onToggleBoolean,
  onUpdateSecret,
  onMarkClearSecret,
}: SettingFieldRendererProps) {
  return (
    <div className="space-y-2.5">
      {item.valueType === 'number' && PRESET_OPTIONS[item.key] && (
        <div className="flex flex-wrap items-center gap-1.5">
          {PRESET_OPTIONS[item.key].map((preset) => {
            const isSelected = currentInput.trim() === String(preset);
            return (
              <button
                key={preset}
                type="button"
                onClick={() => onUpdateField(item.key, String(preset))}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold border transition-all duration-150 cursor-pointer hover:-translate-y-0.5 active:scale-95 ${
                  isSelected
                    ? 'bg-primary text-white border-primary shadow-sm shadow-primary/25'
                    : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container hover:border-primary/30'
                }`}
              >
                {formatPresetLabel(preset, item.unit)}
              </button>
            );
          })}
        </div>
      )}

      {item.valueType === 'number' && (
        <div className="flex items-center gap-2">
          <input
            type="number"
            min={item.minValue ?? undefined}
            max={item.maxValue ?? undefined}
            step={1}
            required
            aria-label={labelText}
            value={currentInput}
            onChange={(e) => onUpdateField(item.key, e.target.value)}
            className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono font-semibold text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
          />
          {item.unit && (
            <span className="text-sm font-medium text-on-surface-variant bg-surface-container px-3.5 py-2.5 rounded-xl shrink-0">
              {item.unit}
            </span>
          )}
        </div>
      )}

      {item.valueType === 'select' && (
        <select
          aria-label={labelText}
          value={currentInput}
          onChange={(e) => onUpdateField(item.key, e.target.value)}
          className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono font-semibold text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary cursor-pointer"
        >
          {(item.options ?? []).map((opt) => (
            <option key={opt} value={opt}>
              {SELECT_OPTION_LABELS[opt] ?? opt}
            </option>
          ))}
        </select>
      )}

      {item.valueType === 'boolean' && (
        <div className="flex items-center justify-between bg-surface-base border border-border-hairline rounded-xl px-4 py-2.5 transition-all duration-200 hover:border-primary/40">
          <span className="text-sm font-semibold text-on-surface">
            {currentInput === 'true' ? 'Đang bật' : 'Đang tắt'}
          </span>
          <button
            type="button"
            role="switch"
            aria-checked={currentInput === 'true'}
            onClick={() => onToggleBoolean(item.key)}
            className={`relative inline-flex h-7 w-12 items-center rounded-full transition-all duration-200 cursor-pointer ${
              currentInput === 'true'
                ? 'bg-primary shadow-sm shadow-primary/30'
                : 'bg-surface-container-high'
            }`}
          >
            <span
              className={`inline-block h-5 w-5 transform rounded-full bg-white shadow-sm transition-transform duration-200 ${
                currentInput === 'true' ? 'translate-x-6' : 'translate-x-1'
              }`}
            />
          </button>
        </div>
      )}

      {item.valueType === 'text' && (
        <>
          {TEXT_PRESET_OPTIONS[item.key] && (
            <div className="flex flex-wrap items-center gap-1.5">
              {TEXT_PRESET_OPTIONS[item.key].map((preset) => {
                const isSelected = currentInput.trim() === preset;
                return (
                  <button
                    key={preset}
                    type="button"
                    onClick={() => onUpdateField(item.key, preset)}
                    className={`px-2.5 py-1.5 rounded-lg text-xs font-mono font-semibold border transition-all duration-150 cursor-pointer hover:-translate-y-0.5 active:scale-95 ${
                      isSelected
                        ? 'bg-primary text-white border-primary shadow-sm shadow-primary/25'
                        : 'bg-surface-base text-on-surface border-border-hairline hover:bg-surface-container hover:border-primary/30'
                    }`}
                  >
                    {preset}
                  </button>
                );
              })}
            </div>
          )}
          <input
            type="text"
            required={
              item.category !== 'EMAIL_SMTP' &&
              (item.category !== 'PHARMACY_PROFILE' || item.key === 'PharmacyName') &&
              item.key !== 'ReceiptGreetingMessage' &&
              item.key !== 'ReceiptUsageNote'
            }
            aria-label={labelText}
            value={currentInput}
            onChange={(e) => onUpdateField(item.key, e.target.value)}
            className="w-full px-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
          />
        </>
      )}

      {item.valueType === 'secret' && (
        <div className="space-y-2">
          <div className="flex items-center gap-2">
            <div className="relative flex-1">
              <KeyRound className="w-4 h-4 text-outline absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="password"
                autoComplete="new-password"
                aria-label={labelText}
                placeholder={
                  isClearingThisSecret
                    ? 'Sẽ xóa khi lưu'
                    : item.hasSecretValue
                      ? `Đã lưu (${item.value})`
                      : 'Nhập mật khẩu mới...'
                }
                value={currentInput}
                onChange={(e) => onUpdateSecret(item.key, e.target.value)}
                className="w-full pl-10 pr-3.5 py-2.5 rounded-xl border border-border-hairline bg-surface-base text-[15px] font-mono text-on-surface transition-all duration-200 hover:border-primary/40 focus:outline-none focus:ring-4 focus:ring-primary/15 focus:border-primary"
              />
            </div>
            {item.hasSecretValue && !isClearingThisSecret && (
              <button
                type="button"
                onClick={() => onMarkClearSecret(item.key)}
                className="inline-flex items-center gap-1.5 px-3 py-2.5 rounded-xl border border-border-hairline text-sm font-semibold text-red-600 hover:bg-red-50 transition-all duration-150 cursor-pointer active:scale-95 shrink-0"
                title="Xóa"
              >
                <Trash2 className="w-4 h-4" />
                Xóa
              </button>
            )}
          </div>
        </div>
      )}
    </div>
  );
}
