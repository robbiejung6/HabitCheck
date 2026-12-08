const { defineConfig } = require("@playwright/test");
const { randomBytes } = require("node:crypto");
const path = require("node:path");

const baseURL = "http://127.0.0.1:15299";
// Workers inherit the same throwaway key as the test API.
process.env.HABITCHECK_BROWSER_KEY ??= randomBytes(32).toString("base64");

module.exports = defineConfig({
  use: { baseURL, channel: "msedge", timezoneId: "America/New_York" },
  webServer: {
    cwd: path.join(__dirname, "..", "HabitCheck.Api"),
    command: `dotnet run --no-launch-profile -- --Storage=Memory --urls=${baseURL}`,
    url: baseURL,
    reuseExistingServer: false,
    env: {
      DOTNET_ENVIRONMENT: "Production",
      ASPNETCORE_ENVIRONMENT: "Production",
      Authentication__Schemes__Bearer__ValidIssuer: "habitcheck-browser",
      Authentication__Schemes__Bearer__ValidAudiences__0: "habitcheck-browser",
      Authentication__Schemes__Bearer__SigningKeys__0__Issuer: "habitcheck-browser",
      Authentication__Schemes__Bearer__SigningKeys__0__Value: process.env.HABITCHECK_BROWSER_KEY
    }
  }
});
