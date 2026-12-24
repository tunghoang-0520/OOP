export function gopLop(...danhSachLop: Array<string | false | null | undefined>): string {
  return danhSachLop.filter(Boolean).join(' ');
}
