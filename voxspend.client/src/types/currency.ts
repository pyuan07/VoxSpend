// =================================================================
// Currency Types and Constants
// Standardized currency implementation matching backend enum
// =================================================================

/**
 * Currency information interface
 */
export interface CurrencyInfo {
  code: string;
  symbol: string;
  name: string;
  decimalPlaces?: number;
}

/**
 * Complete currency code enum matching backend VoxSpend.Data.Enums.CurrencyCode
 * This ensures frontend-backend consistency
 */
export enum CurrencyCode {
  AED = 'AED', // United Arab Emirates Dirham
  AFN = 'AFN', // Afghan Afghani
  ALL = 'ALL', // Albanian Lek
  AMD = 'AMD', // Armenian Dram
  ANG = 'ANG', // Netherlands Antillean Guilder
  AOA = 'AOA', // Angolan Kwanza
  ARS = 'ARS', // Argentine Peso
  AUD = 'AUD', // Australian Dollar
  AWG = 'AWG', // Aruban Florin
  AZN = 'AZN', // Azerbaijani Manat
  BAM = 'BAM', // Bosnia and Herzegovina Convertible Mark
  BBD = 'BBD', // Barbadian Dollar
  BDT = 'BDT', // Bangladeshi Taka
  BGN = 'BGN', // Bulgarian Lev
  BHD = 'BHD', // Bahraini Dinar
  BIF = 'BIF', // Burundian Franc
  BMD = 'BMD', // Bermudian Dollar
  BND = 'BND', // Brunei Dollar
  BOB = 'BOB', // Bolivian Boliviano
  BRL = 'BRL', // Brazilian Real
  BSD = 'BSD', // Bahamian Dollar
  BTN = 'BTN', // Bhutanese Ngultrum
  BWP = 'BWP', // Botswana Pula
  BYN = 'BYN', // Belarusian Ruble
  BZD = 'BZD', // Belize Dollar
  CAD = 'CAD', // Canadian Dollar
  CDF = 'CDF', // Congolese Franc
  CHF = 'CHF', // Swiss Franc
  CLP = 'CLP', // Chilean Peso
  CNY = 'CNY', // Chinese Yuan
  COP = 'COP', // Colombian Peso
  CRC = 'CRC', // Costa Rican Colón
  CUP = 'CUP', // Cuban Peso
  CVE = 'CVE', // Cape Verdean Escudo
  CZK = 'CZK', // Czech Koruna
  DJF = 'DJF', // Djiboutian Franc
  DKK = 'DKK', // Danish Krone
  DOP = 'DOP', // Dominican Peso
  DZD = 'DZD', // Algerian Dinar
  EGP = 'EGP', // Egyptian Pound
  ERN = 'ERN', // Eritrean Nakfa
  ETB = 'ETB', // Ethiopian Birr
  EUR = 'EUR', // Euro
  FJD = 'FJD', // Fijian Dollar
  FKP = 'FKP', // Falkland Islands Pound
  FOK = 'FOK', // Faroese Króna
  GBP = 'GBP', // British Pound Sterling
  GEL = 'GEL', // Georgian Lari
  GGP = 'GGP', // Guernsey Pound
  GHS = 'GHS', // Ghanaian Cedi
  GIP = 'GIP', // Gibraltar Pound
  GMD = 'GMD', // Gambian Dalasi
  GNF = 'GNF', // Guinean Franc
  GTQ = 'GTQ', // Guatemalan Quetzal
  GYD = 'GYD', // Guyanese Dollar
  HKD = 'HKD', // Hong Kong Dollar
  HNL = 'HNL', // Honduran Lempira
  HRK = 'HRK', // Croatian Kuna
  HTG = 'HTG', // Haitian Gourde
  HUF = 'HUF', // Hungarian Forint
  IDR = 'IDR', // Indonesian Rupiah
  ILS = 'ILS', // Israeli New Shekel
  IMP = 'IMP', // Isle of Man Pound
  INR = 'INR', // Indian Rupee
  IQD = 'IQD', // Iraqi Dinar
  IRR = 'IRR', // Iranian Rial
  ISK = 'ISK', // Icelandic Króna
  JEP = 'JEP', // Jersey Pound
  JMD = 'JMD', // Jamaican Dollar
  JOD = 'JOD', // Jordanian Dinar
  JPY = 'JPY', // Japanese Yen
  KES = 'KES', // Kenyan Shilling
  KGS = 'KGS', // Kyrgyzstani Som
  KHR = 'KHR', // Cambodian Riel
  KID = 'KID', // Kiribati Dollar
  KMF = 'KMF', // Comorian Franc
  KRW = 'KRW', // South Korean Won
  KWD = 'KWD', // Kuwaiti Dinar
  KYD = 'KYD', // Cayman Islands Dollar
  KZT = 'KZT', // Kazakhstani Tenge
  LAK = 'LAK', // Lao Kip
  LBP = 'LBP', // Lebanese Pound
  LKR = 'LKR', // Sri Lankan Rupee
  LRD = 'LRD', // Liberian Dollar
  LSL = 'LSL', // Lesotho Loti
  LYD = 'LYD', // Libyan Dinar
  MAD = 'MAD', // Moroccan Dirham
  MDL = 'MDL', // Moldovan Leu
  MGA = 'MGA', // Malagasy Ariary
  MKD = 'MKD', // North Macedonian Denar
  MMK = 'MMK', // Myanmar Kyat
  MNT = 'MNT', // Mongolian Tögrög
  MOP = 'MOP', // Macanese Pataca
  MRU = 'MRU', // Mauritanian Ouguiya
  MUR = 'MUR', // Mauritian Rupee
  MVR = 'MVR', // Maldivian Rufiyaa
  MWK = 'MWK', // Malawian Kwacha
  MXN = 'MXN', // Mexican Peso
  MYR = 'MYR', // Malaysian Ringgit
  MZN = 'MZN', // Mozambican Metical
  NAD = 'NAD', // Namibian Dollar
  NGN = 'NGN', // Nigerian Naira
  NIO = 'NIO', // Nicaraguan Córdoba
  NOK = 'NOK', // Norwegian Krone
  NPR = 'NPR', // Nepalese Rupee
  NZD = 'NZD', // New Zealand Dollar
  OMR = 'OMR', // Omani Rial
  PAB = 'PAB', // Panamanian Balboa
  PEN = 'PEN', // Peruvian Sol
  PGK = 'PGK', // Papua New Guinean Kina
  PHP = 'PHP', // Philippine Peso
  PKR = 'PKR', // Pakistani Rupee
  PLN = 'PLN', // Polish Złoty
  PYG = 'PYG', // Paraguayan Guaraní
  QAR = 'QAR', // Qatari Riyal
  RON = 'RON', // Romanian Leu
  RSD = 'RSD', // Serbian Dinar
  RUB = 'RUB', // Russian Ruble
  RWF = 'RWF', // Rwandan Franc
  SAR = 'SAR', // Saudi Riyal
  SBD = 'SBD', // Solomon Islands Dollar
  SCR = 'SCR', // Seychellois Rupee
  SDG = 'SDG', // Sudanese Pound
  SEK = 'SEK', // Swedish Krona
  SGD = 'SGD', // Singapore Dollar
  SHP = 'SHP', // Saint Helena Pound
  SLE = 'SLE', // Sierra Leonean Leone
  SLL = 'SLL', // Sierra Leonean Leone (Old)
  SOS = 'SOS', // Somali Shilling
  SRD = 'SRD', // Surinamese Dollar
  SSP = 'SSP', // South Sudanese Pound
  STN = 'STN', // São Tomé and Príncipe Dobra
  SYP = 'SYP', // Syrian Pound
  SZL = 'SZL', // Eswatini Lilangeni
  THB = 'THB', // Thai Baht
  TJS = 'TJS', // Tajikistani Somoni
  TMT = 'TMT', // Turkmenistani Manat
  TND = 'TND', // Tunisian Dinar
  TOP = 'TOP', // Tongan Paʻanga
  TRY = 'TRY', // Turkish Lira
  TTD = 'TTD', // Trinidad and Tobago Dollar
  TVD = 'TVD', // Tuvaluan Dollar
  TWD = 'TWD', // New Taiwan Dollar
  TZS = 'TZS', // Tanzanian Shilling
  UAH = 'UAH', // Ukrainian Hryvnia
  UGX = 'UGX', // Ugandan Shilling
  USD = 'USD', // United States Dollar
  UYU = 'UYU', // Uruguayan Peso
  UZS = 'UZS', // Uzbekistani So'm
  VES = 'VES', // Venezuelan Bolívar
  VND = 'VND', // Vietnamese Đồng
  VUV = 'VUV', // Vanuatu Vatu
  WST = 'WST', // Samoan Tālā
  XAF = 'XAF', // Central African CFA Franc
  XCD = 'XCD', // East Caribbean Dollar
  XOF = 'XOF', // West African CFA Franc
  XPF = 'XPF', // CFP Franc
  YER = 'YER', // Yemeni Rial
  ZAR = 'ZAR', // South African Rand
  ZMW = 'ZMW', // Zambian Kwacha
  ZWL = 'ZWL', // Zimbabwean Dollar
}

/**
 * Currency type for use throughout the application
 */
export type CurrencyCodeType = CurrencyCode;

/**
 * Complete currency information mapping
 * Provides symbols, names, and decimal places for each currency
 */
export const CURRENCY_INFO: Record<CurrencyCode, CurrencyInfo> = {
  [CurrencyCode.AED]: { code: 'AED', symbol: 'د.إ', name: 'UAE Dirham', decimalPlaces: 2 },
  [CurrencyCode.AFN]: { code: 'AFN', symbol: '؋', name: 'Afghan Afghani', decimalPlaces: 2 },
  [CurrencyCode.ALL]: { code: 'ALL', symbol: 'L', name: 'Albanian Lek', decimalPlaces: 2 },
  [CurrencyCode.AMD]: { code: 'AMD', symbol: '֏', name: 'Armenian Dram', decimalPlaces: 2 },
  [CurrencyCode.ANG]: { code: 'ANG', symbol: 'ƒ', name: 'Netherlands Antillean Guilder', decimalPlaces: 2 },
  [CurrencyCode.AOA]: { code: 'AOA', symbol: 'Kz', name: 'Angolan Kwanza', decimalPlaces: 2 },
  [CurrencyCode.ARS]: { code: 'ARS', symbol: '$', name: 'Argentine Peso', decimalPlaces: 2 },
  [CurrencyCode.AUD]: { code: 'AUD', symbol: 'A$', name: 'Australian Dollar', decimalPlaces: 2 },
  [CurrencyCode.AWG]: { code: 'AWG', symbol: 'ƒ', name: 'Aruban Florin', decimalPlaces: 2 },
  [CurrencyCode.AZN]: { code: 'AZN', symbol: '₼', name: 'Azerbaijani Manat', decimalPlaces: 2 },
  [CurrencyCode.BAM]: { code: 'BAM', symbol: 'KM', name: 'Bosnia-Herzegovina Convertible Mark', decimalPlaces: 2 },
  [CurrencyCode.BBD]: { code: 'BBD', symbol: 'Bds$', name: 'Barbadian Dollar', decimalPlaces: 2 },
  [CurrencyCode.BDT]: { code: 'BDT', symbol: '৳', name: 'Bangladeshi Taka', decimalPlaces: 2 },
  [CurrencyCode.BGN]: { code: 'BGN', symbol: 'лв', name: 'Bulgarian Lev', decimalPlaces: 2 },
  [CurrencyCode.BHD]: { code: 'BHD', symbol: '.د.ب', name: 'Bahraini Dinar', decimalPlaces: 3 },
  [CurrencyCode.BIF]: { code: 'BIF', symbol: 'FBu', name: 'Burundian Franc', decimalPlaces: 0 },
  [CurrencyCode.BMD]: { code: 'BMD', symbol: 'BD$', name: 'Bermudian Dollar', decimalPlaces: 2 },
  [CurrencyCode.BND]: { code: 'BND', symbol: 'B$', name: 'Brunei Dollar', decimalPlaces: 2 },
  [CurrencyCode.BOB]: { code: 'BOB', symbol: 'Bs.', name: 'Bolivian Boliviano', decimalPlaces: 2 },
  [CurrencyCode.BRL]: { code: 'BRL', symbol: 'R$', name: 'Brazilian Real', decimalPlaces: 2 },
  [CurrencyCode.BSD]: { code: 'BSD', symbol: 'B$', name: 'Bahamian Dollar', decimalPlaces: 2 },
  [CurrencyCode.BTN]: { code: 'BTN', symbol: 'Nu.', name: 'Bhutanese Ngultrum', decimalPlaces: 2 },
  [CurrencyCode.BWP]: { code: 'BWP', symbol: 'P', name: 'Botswana Pula', decimalPlaces: 2 },
  [CurrencyCode.BYN]: { code: 'BYN', symbol: 'Br', name: 'Belarusian Ruble', decimalPlaces: 2 },
  [CurrencyCode.BZD]: { code: 'BZD', symbol: 'BZ$', name: 'Belize Dollar', decimalPlaces: 2 },
  [CurrencyCode.CAD]: { code: 'CAD', symbol: 'C$', name: 'Canadian Dollar', decimalPlaces: 2 },
  [CurrencyCode.CDF]: { code: 'CDF', symbol: 'FC', name: 'Congolese Franc', decimalPlaces: 2 },
  [CurrencyCode.CHF]: { code: 'CHF', symbol: 'CHF', name: 'Swiss Franc', decimalPlaces: 2 },
  [CurrencyCode.CLP]: { code: 'CLP', symbol: '$', name: 'Chilean Peso', decimalPlaces: 0 },
  [CurrencyCode.CNY]: { code: 'CNY', symbol: '¥', name: 'Chinese Yuan', decimalPlaces: 2 },
  [CurrencyCode.COP]: { code: 'COP', symbol: '$', name: 'Colombian Peso', decimalPlaces: 2 },
  [CurrencyCode.CRC]: { code: 'CRC', symbol: '₡', name: 'Costa Rican Colón', decimalPlaces: 2 },
  [CurrencyCode.CUP]: { code: 'CUP', symbol: '$', name: 'Cuban Peso', decimalPlaces: 2 },
  [CurrencyCode.CVE]: { code: 'CVE', symbol: '$', name: 'Cape Verdean Escudo', decimalPlaces: 2 },
  [CurrencyCode.CZK]: { code: 'CZK', symbol: 'Kč', name: 'Czech Koruna', decimalPlaces: 2 },
  [CurrencyCode.DJF]: { code: 'DJF', symbol: 'Fdj', name: 'Djiboutian Franc', decimalPlaces: 0 },
  [CurrencyCode.DKK]: { code: 'DKK', symbol: 'kr', name: 'Danish Krone', decimalPlaces: 2 },
  [CurrencyCode.DOP]: { code: 'DOP', symbol: 'RD$', name: 'Dominican Peso', decimalPlaces: 2 },
  [CurrencyCode.DZD]: { code: 'DZD', symbol: 'دج', name: 'Algerian Dinar', decimalPlaces: 2 },
  [CurrencyCode.EGP]: { code: 'EGP', symbol: '£', name: 'Egyptian Pound', decimalPlaces: 2 },
  [CurrencyCode.ERN]: { code: 'ERN', symbol: 'Nfk', name: 'Eritrean Nakfa', decimalPlaces: 2 },
  [CurrencyCode.ETB]: { code: 'ETB', symbol: 'Br', name: 'Ethiopian Birr', decimalPlaces: 2 },
  [CurrencyCode.EUR]: { code: 'EUR', symbol: '€', name: 'Euro', decimalPlaces: 2 },
  [CurrencyCode.FJD]: { code: 'FJD', symbol: 'FJ$', name: 'Fijian Dollar', decimalPlaces: 2 },
  [CurrencyCode.FKP]: { code: 'FKP', symbol: '£', name: 'Falkland Islands Pound', decimalPlaces: 2 },
  [CurrencyCode.FOK]: { code: 'FOK', symbol: 'kr', name: 'Faroese Króna', decimalPlaces: 2 },
  [CurrencyCode.GBP]: { code: 'GBP', symbol: '£', name: 'British Pound', decimalPlaces: 2 },
  [CurrencyCode.GEL]: { code: 'GEL', symbol: '₾', name: 'Georgian Lari', decimalPlaces: 2 },
  [CurrencyCode.GGP]: { code: 'GGP', symbol: '£', name: 'Guernsey Pound', decimalPlaces: 2 },
  [CurrencyCode.GHS]: { code: 'GHS', symbol: 'GH₵', name: 'Ghanaian Cedi', decimalPlaces: 2 },
  [CurrencyCode.GIP]: { code: 'GIP', symbol: '£', name: 'Gibraltar Pound', decimalPlaces: 2 },
  [CurrencyCode.GMD]: { code: 'GMD', symbol: 'D', name: 'Gambian Dalasi', decimalPlaces: 2 },
  [CurrencyCode.GNF]: { code: 'GNF', symbol: 'FG', name: 'Guinean Franc', decimalPlaces: 0 },
  [CurrencyCode.GTQ]: { code: 'GTQ', symbol: 'Q', name: 'Guatemalan Quetzal', decimalPlaces: 2 },
  [CurrencyCode.GYD]: { code: 'GYD', symbol: 'GY$', name: 'Guyanese Dollar', decimalPlaces: 2 },
  [CurrencyCode.HKD]: { code: 'HKD', symbol: 'HK$', name: 'Hong Kong Dollar', decimalPlaces: 2 },
  [CurrencyCode.HNL]: { code: 'HNL', symbol: 'L', name: 'Honduran Lempira', decimalPlaces: 2 },
  [CurrencyCode.HRK]: { code: 'HRK', symbol: 'kn', name: 'Croatian Kuna', decimalPlaces: 2 },
  [CurrencyCode.HTG]: { code: 'HTG', symbol: 'G', name: 'Haitian Gourde', decimalPlaces: 2 },
  [CurrencyCode.HUF]: { code: 'HUF', symbol: 'Ft', name: 'Hungarian Forint', decimalPlaces: 2 },
  [CurrencyCode.IDR]: { code: 'IDR', symbol: 'Rp', name: 'Indonesian Rupiah', decimalPlaces: 2 },
  [CurrencyCode.ILS]: { code: 'ILS', symbol: '₪', name: 'Israeli New Shekel', decimalPlaces: 2 },
  [CurrencyCode.IMP]: { code: 'IMP', symbol: '£', name: 'Isle of Man Pound', decimalPlaces: 2 },
  [CurrencyCode.INR]: { code: 'INR', symbol: '₹', name: 'Indian Rupee', decimalPlaces: 2 },
  [CurrencyCode.IQD]: { code: 'IQD', symbol: 'ع.د', name: 'Iraqi Dinar', decimalPlaces: 3 },
  [CurrencyCode.IRR]: { code: 'IRR', symbol: '﷼', name: 'Iranian Rial', decimalPlaces: 2 },
  [CurrencyCode.ISK]: { code: 'ISK', symbol: 'kr', name: 'Icelandic Króna', decimalPlaces: 0 },
  [CurrencyCode.JEP]: { code: 'JEP', symbol: '£', name: 'Jersey Pound', decimalPlaces: 2 },
  [CurrencyCode.JMD]: { code: 'JMD', symbol: 'J$', name: 'Jamaican Dollar', decimalPlaces: 2 },
  [CurrencyCode.JOD]: { code: 'JOD', symbol: 'JD', name: 'Jordanian Dinar', decimalPlaces: 3 },
  [CurrencyCode.JPY]: { code: 'JPY', symbol: '¥', name: 'Japanese Yen', decimalPlaces: 0 },
  [CurrencyCode.KES]: { code: 'KES', symbol: 'KSh', name: 'Kenyan Shilling', decimalPlaces: 2 },
  [CurrencyCode.KGS]: { code: 'KGS', symbol: 'лв', name: 'Kyrgyzstani Som', decimalPlaces: 2 },
  [CurrencyCode.KHR]: { code: 'KHR', symbol: '៛', name: 'Cambodian Riel', decimalPlaces: 2 },
  [CurrencyCode.KID]: { code: 'KID', symbol: '$', name: 'Kiribati Dollar', decimalPlaces: 2 },
  [CurrencyCode.KMF]: { code: 'KMF', symbol: 'CF', name: 'Comorian Franc', decimalPlaces: 0 },
  [CurrencyCode.KRW]: { code: 'KRW', symbol: '₩', name: 'South Korean Won', decimalPlaces: 0 },
  [CurrencyCode.KWD]: { code: 'KWD', symbol: 'KD', name: 'Kuwaiti Dinar', decimalPlaces: 3 },
  [CurrencyCode.KYD]: { code: 'KYD', symbol: '$', name: 'Cayman Islands Dollar', decimalPlaces: 2 },
  [CurrencyCode.KZT]: { code: 'KZT', symbol: '₸', name: 'Kazakhstani Tenge', decimalPlaces: 2 },
  [CurrencyCode.LAK]: { code: 'LAK', symbol: '₭', name: 'Lao Kip', decimalPlaces: 2 },
  [CurrencyCode.LBP]: { code: 'LBP', symbol: '£', name: 'Lebanese Pound', decimalPlaces: 2 },
  [CurrencyCode.LKR]: { code: 'LKR', symbol: '₨', name: 'Sri Lankan Rupee', decimalPlaces: 2 },
  [CurrencyCode.LRD]: { code: 'LRD', symbol: 'L$', name: 'Liberian Dollar', decimalPlaces: 2 },
  [CurrencyCode.LSL]: { code: 'LSL', symbol: 'M', name: 'Lesotho Loti', decimalPlaces: 2 },
  [CurrencyCode.LYD]: { code: 'LYD', symbol: 'LD', name: 'Libyan Dinar', decimalPlaces: 3 },
  [CurrencyCode.MAD]: { code: 'MAD', symbol: 'MAD', name: 'Moroccan Dirham', decimalPlaces: 2 },
  [CurrencyCode.MDL]: { code: 'MDL', symbol: 'L', name: 'Moldovan Leu', decimalPlaces: 2 },
  [CurrencyCode.MGA]: { code: 'MGA', symbol: 'Ar', name: 'Malagasy Ariary', decimalPlaces: 2 },
  [CurrencyCode.MKD]: { code: 'MKD', symbol: 'ден', name: 'Macedonian Denar', decimalPlaces: 2 },
  [CurrencyCode.MMK]: { code: 'MMK', symbol: 'K', name: 'Myanmar Kyat', decimalPlaces: 2 },
  [CurrencyCode.MNT]: { code: 'MNT', symbol: '₮', name: 'Mongolian Tugrik', decimalPlaces: 2 },
  [CurrencyCode.MOP]: { code: 'MOP', symbol: 'MOP$', name: 'Macanese Pataca', decimalPlaces: 2 },
  [CurrencyCode.MRU]: { code: 'MRU', symbol: 'UM', name: 'Mauritanian Ouguiya', decimalPlaces: 2 },
  [CurrencyCode.MUR]: { code: 'MUR', symbol: '₨', name: 'Mauritian Rupee', decimalPlaces: 2 },
  [CurrencyCode.MVR]: { code: 'MVR', symbol: '.ރ', name: 'Maldivian Rufiyaa', decimalPlaces: 2 },
  [CurrencyCode.MWK]: { code: 'MWK', symbol: 'MK', name: 'Malawian Kwacha', decimalPlaces: 2 },
  [CurrencyCode.MXN]: { code: 'MXN', symbol: '$', name: 'Mexican Peso', decimalPlaces: 2 },
  [CurrencyCode.MYR]: { code: 'MYR', symbol: 'RM', name: 'Malaysian Ringgit', decimalPlaces: 2 },
  [CurrencyCode.MZN]: { code: 'MZN', symbol: 'MT', name: 'Mozambican Metical', decimalPlaces: 2 },
  [CurrencyCode.NAD]: { code: 'NAD', symbol: 'N$', name: 'Namibian Dollar', decimalPlaces: 2 },
  [CurrencyCode.NGN]: { code: 'NGN', symbol: '₦', name: 'Nigerian Naira', decimalPlaces: 2 },
  [CurrencyCode.NIO]: { code: 'NIO', symbol: 'C$', name: 'Nicaraguan Córdoba', decimalPlaces: 2 },
  [CurrencyCode.NOK]: { code: 'NOK', symbol: 'kr', name: 'Norwegian Krone', decimalPlaces: 2 },
  [CurrencyCode.NPR]: { code: 'NPR', symbol: '₨', name: 'Nepalese Rupee', decimalPlaces: 2 },
  [CurrencyCode.NZD]: { code: 'NZD', symbol: 'NZ$', name: 'New Zealand Dollar', decimalPlaces: 2 },
  [CurrencyCode.OMR]: { code: 'OMR', symbol: '﷼', name: 'Omani Rial', decimalPlaces: 3 },
  [CurrencyCode.PAB]: { code: 'PAB', symbol: 'B/.', name: 'Panamanian Balboa', decimalPlaces: 2 },
  [CurrencyCode.PEN]: { code: 'PEN', symbol: 'S/', name: 'Peruvian Sol', decimalPlaces: 2 },
  [CurrencyCode.PGK]: { code: 'PGK', symbol: 'K', name: 'Papua New Guinean Kina', decimalPlaces: 2 },
  [CurrencyCode.PHP]: { code: 'PHP', symbol: '₱', name: 'Philippine Peso', decimalPlaces: 2 },
  [CurrencyCode.PKR]: { code: 'PKR', symbol: '₨', name: 'Pakistani Rupee', decimalPlaces: 2 },
  [CurrencyCode.PLN]: { code: 'PLN', symbol: 'zł', name: 'Polish Złoty', decimalPlaces: 2 },
  [CurrencyCode.PYG]: { code: 'PYG', symbol: 'Gs', name: 'Paraguayan Guarani', decimalPlaces: 0 },
  [CurrencyCode.QAR]: { code: 'QAR', symbol: '﷼', name: 'Qatari Rial', decimalPlaces: 2 },
  [CurrencyCode.RON]: { code: 'RON', symbol: 'lei', name: 'Romanian Leu', decimalPlaces: 2 },
  [CurrencyCode.RSD]: { code: 'RSD', symbol: 'Дин.', name: 'Serbian Dinar', decimalPlaces: 2 },
  [CurrencyCode.RUB]: { code: 'RUB', symbol: '₽', name: 'Russian Ruble', decimalPlaces: 2 },
  [CurrencyCode.RWF]: { code: 'RWF', symbol: 'R₣', name: 'Rwandan Franc', decimalPlaces: 0 },
  [CurrencyCode.SAR]: { code: 'SAR', symbol: '﷼', name: 'Saudi Riyal', decimalPlaces: 2 },
  [CurrencyCode.SBD]: { code: 'SBD', symbol: '$', name: 'Solomon Islands Dollar', decimalPlaces: 2 },
  [CurrencyCode.SCR]: { code: 'SCR', symbol: '₨', name: 'Seychellois Rupee', decimalPlaces: 2 },
  [CurrencyCode.SDG]: { code: 'SDG', symbol: 'LS', name: 'Sudanese Pound', decimalPlaces: 2 },
  [CurrencyCode.SEK]: { code: 'SEK', symbol: 'kr', name: 'Swedish Krona', decimalPlaces: 2 },
  [CurrencyCode.SGD]: { code: 'SGD', symbol: 'S$', name: 'Singapore Dollar', decimalPlaces: 2 },
  [CurrencyCode.SHP]: { code: 'SHP', symbol: '£', name: 'Saint Helena Pound', decimalPlaces: 2 },
  [CurrencyCode.SLE]: { code: 'SLE', symbol: 'Le', name: 'Sierra Leonean Leone', decimalPlaces: 2 },
  [CurrencyCode.SLL]: { code: 'SLL', symbol: 'Le', name: 'Sierra Leonean Leone (Old)', decimalPlaces: 2 },
  [CurrencyCode.SOS]: { code: 'SOS', symbol: 'S', name: 'Somali Shilling', decimalPlaces: 2 },
  [CurrencyCode.SRD]: { code: 'SRD', symbol: '$', name: 'Surinamese Dollar', decimalPlaces: 2 },
  [CurrencyCode.SSP]: { code: 'SSP', symbol: '£', name: 'South Sudanese Pound', decimalPlaces: 2 },
  [CurrencyCode.STN]: { code: 'STN', symbol: 'Db', name: 'São Tomé and Príncipe Dobra', decimalPlaces: 2 },
  [CurrencyCode.SYP]: { code: 'SYP', symbol: '£', name: 'Syrian Pound', decimalPlaces: 2 },
  [CurrencyCode.SZL]: { code: 'SZL', symbol: 'E', name: 'Swazi Lilangeni', decimalPlaces: 2 },
  [CurrencyCode.THB]: { code: 'THB', symbol: '฿', name: 'Thai Baht', decimalPlaces: 2 },
  [CurrencyCode.TJS]: { code: 'TJS', symbol: 'SM', name: 'Tajikistani Somoni', decimalPlaces: 2 },
  [CurrencyCode.TMT]: { code: 'TMT', symbol: 'T', name: 'Turkmenistan Manat', decimalPlaces: 2 },
  [CurrencyCode.TND]: { code: 'TND', symbol: 'د.ت', name: 'Tunisian Dinar', decimalPlaces: 3 },
  [CurrencyCode.TOP]: { code: 'TOP', symbol: 'T$', name: 'Tongan Paʻanga', decimalPlaces: 2 },
  [CurrencyCode.TRY]: { code: 'TRY', symbol: '₺', name: 'Turkish Lira', decimalPlaces: 2 },
  [CurrencyCode.TTD]: { code: 'TTD', symbol: 'TT$', name: 'Trinidad and Tobago Dollar', decimalPlaces: 2 },
  [CurrencyCode.TVD]: { code: 'TVD', symbol: '$', name: 'Tuvaluan Dollar', decimalPlaces: 2 },
  [CurrencyCode.TWD]: { code: 'TWD', symbol: 'NT$', name: 'New Taiwan Dollar', decimalPlaces: 2 },
  [CurrencyCode.TZS]: { code: 'TZS', symbol: 'TSh', name: 'Tanzanian Shilling', decimalPlaces: 2 },
  [CurrencyCode.UAH]: { code: 'UAH', symbol: '₴', name: 'Ukrainian Hryvnia', decimalPlaces: 2 },
  [CurrencyCode.UGX]: { code: 'UGX', symbol: 'USh', name: 'Ugandan Shilling', decimalPlaces: 0 },
  [CurrencyCode.USD]: { code: 'USD', symbol: '$', name: 'US Dollar', decimalPlaces: 2 },
  [CurrencyCode.UYU]: { code: 'UYU', symbol: '$U', name: 'Uruguayan Peso', decimalPlaces: 2 },
  [CurrencyCode.UZS]: { code: 'UZS', symbol: 'лв', name: 'Uzbekistan Som', decimalPlaces: 2 },
  [CurrencyCode.VES]: { code: 'VES', symbol: 'Bs', name: 'Venezuelan Bolívar', decimalPlaces: 2 },
  [CurrencyCode.VND]: { code: 'VND', symbol: '₫', name: 'Vietnamese Dong', decimalPlaces: 0 },
  [CurrencyCode.VUV]: { code: 'VUV', symbol: 'VT', name: 'Vanuatu Vatu', decimalPlaces: 0 },
  [CurrencyCode.WST]: { code: 'WST', symbol: 'WS$', name: 'Samoan Tala', decimalPlaces: 2 },
  [CurrencyCode.XAF]: { code: 'XAF', symbol: 'FCFA', name: 'CFA Franc BEAC', decimalPlaces: 0 },
  [CurrencyCode.XCD]: { code: 'XCD', symbol: '$', name: 'East Caribbean Dollar', decimalPlaces: 2 },
  [CurrencyCode.XOF]: { code: 'XOF', symbol: 'CFA', name: 'CFA Franc BCEAO', decimalPlaces: 0 },
  [CurrencyCode.XPF]: { code: 'XPF', symbol: '₣', name: 'CFP Franc', decimalPlaces: 0 },
  [CurrencyCode.YER]: { code: 'YER', symbol: '﷼', name: 'Yemeni Rial', decimalPlaces: 2 },
  [CurrencyCode.ZAR]: { code: 'ZAR', symbol: 'R', name: 'South African Rand', decimalPlaces: 2 },
  [CurrencyCode.ZMW]: { code: 'ZMW', symbol: 'ZK', name: 'Zambian Kwacha', decimalPlaces: 2 },
  [CurrencyCode.ZWL]: { code: 'ZWL', symbol: 'Z$', name: 'Zimbabwean Dollar', decimalPlaces: 2 },
};

/**
 * Get currency information by code
 */
export function getCurrencyInfo(code: CurrencyCode): CurrencyInfo {
  return CURRENCY_INFO[code];
}

/**
 * Get currency symbol by code
 */
export function getCurrencySymbol(code: CurrencyCode): string {
  return CURRENCY_INFO[code]?.symbol || code;
}

/**
 * Get currency name by code
 */
export function getCurrencyName(code: CurrencyCode): string {
  return CURRENCY_INFO[code]?.name || code;
}

/**
 * Get decimal places for currency formatting
 */
export function getCurrencyDecimalPlaces(code: CurrencyCode): number {
  return CURRENCY_INFO[code]?.decimalPlaces ?? 2;
}

/**
 * Check if a currency code is valid
 */
export function isValidCurrencyCode(code: string): code is CurrencyCode {
  return Object.values(CurrencyCode).includes(code as CurrencyCode);
}

/**
 * Get list of all supported currencies
 */
export function getAllCurrencies(): CurrencyInfo[] {
  return Object.values(CURRENCY_INFO);
}

/**
 * Currencies to offer in a dropdown: the common ones, plus the stored one when it isn't among them
 * (otherwise the dropdown would show another currency, or none)
 */
export function currencyChoices(current?: string): CurrencyCode[] {
  const common = getCommonCurrencies();
  return current && isValidCurrencyCode(current) && !common.includes(current) ? [current, ...common] : common;
}

/**
 * Get commonly used currencies (for UI dropdowns)
 */
export function getCommonCurrencies(): CurrencyCode[] {
  return [
    CurrencyCode.USD,  // US Dollar
    CurrencyCode.SGD,  // Singapore Dollar
    CurrencyCode.JPY,  // Japanese Yen
    CurrencyCode.TWD,  // New Taiwan Dollar
    CurrencyCode.CNY,  // Chinese Yuan
    CurrencyCode.MYR,  // Malaysian Ringgit
  ];
}