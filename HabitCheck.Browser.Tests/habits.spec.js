const { expect, test } = require("@playwright/test");
const { createHmac } = require("node:crypto");

function demoToken(subject) {
  const encode = value => Buffer.from(JSON.stringify(value)).toString("base64url");
  const payload = {
    sub: subject, iss: "habitcheck-browser", aud: "habitcheck-browser",
    exp: Math.floor(Date.now() / 1000) + 300
  };
  const data = `${encode({ alg: "HS256", typ: "JWT" })}.${encode(payload)}`;
  const key = Buffer.from(process.env.HABITCHECK_BROWSER_KEY, "base64");
  return `${data}.${createHmac("sha256", key).update(data).digest("base64url")}`;
}

test("a habit gets one check-in for the local day and stays private", async ({ page }) => {
  await page.clock.setFixedTime(new Date("2026-12-09T02:00:00Z"));
  await page.goto("/");

  async function showHabits(owner) {
    await page.getByLabel("Short-lived demo token").fill(demoToken(owner));
    await page.getByRole("button", { name: "Show my habits" }).click();
  }
  await showHabits("Demo A");
  await page.getByLabel("New habit name").fill("Walk after lunch");
  await page.getByRole("button", { name: "Add habit" }).click();
  const walk = page.getByRole("article").filter({
    has: page.getByRole("heading", { name: "Walk after lunch", exact: true })
  });
  await expect(walk).toContainText("No check-ins recorded yet.");
  const checkIn = walk.getByRole("button", { name: "Check in today for Walk after lunch" });
  await checkIn.click();
  await expect(walk.getByRole("status")).toHaveText("Checked in for 2026-12-08.");
  await checkIn.click();
  await expect(walk.getByRole("status")).toHaveText("Already checked in for 2026-12-08.");
  await expect(walk.getByRole("listitem")).toHaveText(["2026-12-08"]);

  await page.reload();
  await showHabits("Demo A");
  await expect(walk.getByRole("listitem")).toHaveText(["2026-12-08"]);
  await showHabits("Demo B");
  await expect(page.getByText("You have no habits yet.", { exact: true })).toBeVisible();
  await expect(walk).toHaveCount(0);
});
