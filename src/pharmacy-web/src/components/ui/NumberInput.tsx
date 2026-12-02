import React, { useEffect, useState } from 'react';

export interface NumberInputProps
  extends Omit<React.InputHTMLAttributes<HTMLInputElement>, 'type' | 'value' | 'onChange'> {
  value: number;
  onValueChange: (val: number) => void;
  fallbackValue?: number;
}

/**
 * Controlled numeric input that clears an initial `0` on focus, strips
 * accidental leading zeros (e.g. `050000` -> `50000`), and lets the user
 * clear the field without `0` snapping back mid-typing.
 */
export function NumberInput({
  value,
  onValueChange,
  fallbackValue = 0,
  onFocus,
  onBlur,
  placeholder,
  ...rest
}: NumberInputProps) {
  const [isFocused, setIsFocused] = useState(false);
  const [draft, setDraft] = useState(() => String(value));

  useEffect(() => {
    if (!isFocused) {
      setDraft(String(value));
    }
  }, [value, isFocused]);

  const handleFocus = (e: React.FocusEvent<HTMLInputElement>) => {
    setIsFocused(true);
    if (value === 0) {
      setDraft('');
    } else {
      setDraft(String(value));
      e.currentTarget.select();
    }
    onFocus?.(e);
  };

  const handleChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const cleaned = e.target.value.replace(/^0+(?=\d)/, '');
    setDraft(cleaned);
    if (cleaned === '' || cleaned === '-' || cleaned === '.') {
      onValueChange(fallbackValue);
      return;
    }
    const parsed = Number(cleaned);
    if (!Number.isNaN(parsed)) {
      onValueChange(parsed);
    }
  };

  const handleBlur = (e: React.FocusEvent<HTMLInputElement>) => {
    setIsFocused(false);
    setDraft(String(value));
    onBlur?.(e);
  };

  return (
    <input
      {...rest}
      type="number"
      value={isFocused ? draft : String(value)}
      placeholder={placeholder ?? '0'}
      onFocus={handleFocus}
      onChange={handleChange}
      onBlur={handleBlur}
    />
  );
}
