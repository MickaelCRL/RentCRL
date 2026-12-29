import Owner from "../model/Owner";

export interface CompanyValues {
  isCompany: boolean;
  companyName: string;
  siren: string;
  tradeRegisterCity: string;
}

export function getCompanyValues(owner?: Owner): CompanyValues {
  return {
    isCompany: !!owner?.companyName,
    companyName: owner?.companyName ?? "",
    siren: owner?.siren ?? "",
    tradeRegisterCity: owner?.tradeRegisterCity ?? "",
  };
}

export function isSirenValid(siren: string) {
  return /^\d{9}$/.test(siren);
}

export function isCompanyComplete(values: CompanyValues) {
  return (
    !values.isCompany ||
    (values.companyName.trim() !== "" &&
      isSirenValid(values.siren) &&
      values.tradeRegisterCity.trim() !== "")
  );
}

export function toCompanyRequest(values: CompanyValues) {
  return values.isCompany
    ? {
        companyName: values.companyName.trim(),
        siren: values.siren,
        tradeRegisterCity: values.tradeRegisterCity.trim(),
      }
    : { companyName: null, siren: null, tradeRegisterCity: null };
}
