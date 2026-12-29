// Bridges the Auth0Provider token to code outside React (the axios instance)

type AccessTokenGetter = () => Promise<string>;

let accessTokenGetter: AccessTokenGetter | undefined;

export function setAccessTokenGetter(getter: AccessTokenGetter) {
  accessTokenGetter = getter;
}

export async function getAccessToken(): Promise<string> {
  if (!accessTokenGetter) {
    throw new Error("Auth0 is not initialized yet.");
  }
  return accessTokenGetter();
}
