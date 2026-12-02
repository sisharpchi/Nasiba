import { renderToStaticMarkup } from "react-dom/server";
import { expect, test } from "vitest";
import { LandingPage } from "../src/LandingPage";
import { releaseConfiguration } from "../src/release";

test("pending pilot has no app download", () => {
  const page = renderToStaticMarkup(
    <LandingPage
      release={releaseConfiguration({
        VITE_APP_URL: "https://example.test/download",
      })}
    />,
  );
  expect(page).toContain("Sinov savdosi tayyorlanmoqda");
  expect(page).toContain('href="#hamkor"');
  expect(page).not.toContain("Nasiba ilovasini yuklab olish");
});

test("configured store listing, partner and pilot area appear", () => {
  const page = renderToStaticMarkup(
    <LandingPage
      release={releaseConfiguration({
        VITE_APP_URL:
          "https://play.google.com/store/apps/details?id=uz.nasiba.demo",
        VITE_PARTNER_URL: "https://example.test/nasiba-partner",
        VITE_PILOT_AREA: "Sinov hududi A",
      })}
    />,
  );
  expect(page).toContain(
    "https://play.google.com/store/apps/details?id=uz.nasiba.demo",
  );
  expect(page).toContain("https://example.test/nasiba-partner");
  expect(page).toContain("Sinov hududi A");
  expect(page).not.toContain("Sinov savdosi tayyorlanmoqda");
});

test("malformed and insecure destinations are ignored", () => {
  const release = releaseConfiguration({
    VITE_APP_URL:
      "https://play.google.com.example.test/store/apps/details?id=fake",
    VITE_PARTNER_URL: "javascript:alert(0)",
  });
  expect(release.appUrl).toBeUndefined();
  expect(release.partnerUrl).toBeUndefined();
});
