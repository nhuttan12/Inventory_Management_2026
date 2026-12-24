const currency = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND', maximumFractionDigits: 2 })
export const formatPrice = (value: number | string) => currency.format(Number(value))
