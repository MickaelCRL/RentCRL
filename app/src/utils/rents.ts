import RentLine from "../model/RentLine";

type Occupancy = Pick<RentLine, "period" | "occupancyStart" | "occupancyEnd">;

const monthFormatter = new Intl.DateTimeFormat("fr-FR", { month: "short" });

// The rent is prorated when the lease does not cover the whole month
export function isProrated(rent: Occupancy) {
  const [year, month] = rent.period.split("-").map(Number);
  const daysInMonth = new Date(year, month, 0).getDate();

  return (
    Number(rent.occupancyStart.slice(8, 10)) !== 1 ||
    Number(rent.occupancyEnd.slice(8, 10)) !== daysInMonth
  );
}

// "du 7 au 30 déc."
export function formatOccupancy(rent: Occupancy) {
  const [year, month] = rent.period.split("-").map(Number);
  const monthLabel = monthFormatter.format(new Date(year, month - 1, 1));
  const firstDay = Number(rent.occupancyStart.slice(8, 10));
  const lastDay = Number(rent.occupancyEnd.slice(8, 10));

  return firstDay === lastDay
    ? `le ${firstDay} ${monthLabel}`
    : `du ${firstDay} au ${lastDay} ${monthLabel}`;
}

export function getRemainingAmount(rent: RentLine) {
  return Math.max(
    0,
    rent.total - rent.receivedTenantAmount - rent.receivedHousingAid,
  );
}
