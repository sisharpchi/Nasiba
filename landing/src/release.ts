export type Release = {
  appUrl?: string;
  partnerUrl?: string;
  coverage?: string;
};

function httpsUrl(value: unknown) {
  if (typeof value !== "string" || !value.trim()) return undefined;
  try {
    const url = new URL(value);
    if (
      url.protocol === "https:" &&
      !url.username &&
      !url.password &&
      !url.port
    )
      return url;
  } catch {
    return undefined;
  }
}

export function releaseConfiguration(values: Record<string, unknown>): Release {
  const app = httpsUrl(values.VITE_APP_URL);
  const storeListing =
    app &&
    ((app.hostname === "play.google.com" &&
      app.pathname === "/store/apps/details" &&
      app.searchParams.has("id")) ||
      (app.hostname === "apps.apple.com" &&
        /\/app\/.+\/id\d+$/.test(app.pathname)));
  return {
    appUrl: storeListing ? app.href : undefined,
    partnerUrl: httpsUrl(values.VITE_PARTNER_URL)?.href,
    coverage:
      typeof values.VITE_PILOT_AREA === "string"
        ? values.VITE_PILOT_AREA.trim() || undefined
        : undefined,
  };
}
