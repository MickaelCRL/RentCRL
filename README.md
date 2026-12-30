# RentCRL

RentCRL is a web application that allows landlords to manage their properties, leases and rents.

# How To Simulate Bank Transfers Locally

Stripe runs in test mode: no real money is moved. The [Stripe CLI](https://docs.stripe.com/stripe-cli) is required, and the owner must have completed the Stripe form in the "Encaissement" page.

All the commands below are for PowerShell.

## 1. Forward the Stripe events to the API

Start the API on `http://localhost:5047`, then keep this command running in its own terminal. Without it, the transfers never reach the application.

```powershell
stripe listen --events customer_cash_balance_transaction.created,account.updated --forward-connect-to http://localhost:5047/webhooks/stripe
```

The first time only, run `stripe login` before it, then store the `whsec_...` secret it displays and restart the API. Run this from the folder `./api`:

```powershell
dotnet user-secrets set "StripeSettings:WebhookSecret" "{whsec}" --project RentCRL.Web
```

## 2. Find the Stripe account of the owner

Take the `id` (`acct_...`) of an account with `charges_enabled` set to `True`.

```powershell
(stripe accounts list --limit 100 | ConvertFrom-Json).data | Select-Object id, charges_enabled, email
```

## 3. Find who pays

Each lease has its own customer (`cus_...`), named after the property and the tenant. The one named `CAF` receives the housing aids.

```powershell
(stripe customers list --limit 100 --stripe-account {acct} | ConvertFrom-Json).data | Select-Object id, name
```

## 4. Send a transfer

The amount is in cents: `65000` is 650 €.

From the tenant:

```powershell
stripe test_helpers customers fund_cash_balance {cus_tenant} --amount 65000 --currency eur --reference "LOYER JANVIER" --stripe-account {acct}
```

From the family allowance fund, with the last name of the tenant in the reference:

```powershell
stripe test_helpers customers fund_cash_balance {cus_caf} --amount 20000 --currency eur --reference "CAF LOYER POUR {LASTNAME}" --stripe-account {acct}
```

## What to expect

| Transfer | Result |
| --- | --- |
| Tenant share, housing aid still missing | The rent waits for the housing aid |
| Everything received | The rent is paid and the receipt is emailed to the tenant |
| Less than the tenant share | Counted as a partial payment |
| More than expected, or unknown housing aid | "À vérifier": the owner allocates it in the "Encaissement" page |

- No housing aid is expected for the month the tenant moves in.
- From the 20th, a tenant transfer can pay the next month in advance.
- The housing aid is paid in arrears: it is matched with the previous month, or with the current one from the 20th.
