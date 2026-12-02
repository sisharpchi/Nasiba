import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

for (const width of [390, 1440]) {
  test(`production landing page at ${width}px`, async ({ page }, testInfo) => {
    await page.setViewportSize({ width, height: 844 });
    const response = await page.goto("/", { waitUntil: "domcontentloaded" });
    expect(response?.ok()).toBe(true);
    await expect(page.getByRole("heading", { level: 1 })).toBeVisible();
    await expect(page.getByRole("article")).toHaveCount(2);
    await expect(page.getByRole("listitem")).toHaveCount(3);
    await expect(page.getByText("Sinov savdosi tayyorlanmoqda")).toBeVisible();
    await expect(page.getByRole("link", { name: /yuklab olish/ })).toHaveCount(
      0,
    );
    expect(
      await page.evaluate(() => document.documentElement.scrollWidth),
    ).toBe(width);
    const partner = page.getByRole("link", { name: "Hamkor bo‘lish" });
    await page.keyboard.press("Tab");
    await expect(partner).toBeFocused();
    await expect(partner).toHaveCSS("outline-style", "solid");
    await page.keyboard.press("Enter");
    await expect(page).toHaveURL(/#hamkor$/);
    await expect(
      page.getByRole("heading", { name: "Nasiba bilan hamkor bo‘ling" }),
    ).toBeInViewport();
    expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
    await testInfo.attach(`landing-${width}`, {
      body: await page.screenshot({ fullPage: true }),
      contentType: "image/png",
    });
  });
}
