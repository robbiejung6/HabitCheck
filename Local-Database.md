# Run the local HabitCheck database

This optional Docker Compose setup starts an empty PostgreSQL database for local SQL experiments. It does not create the HabitCheck tables or configure the verified TLS connection the API requires. For a working app, use the [in-memory demo](./README.md#run-it-locally) or follow the [hosted PostgreSQL setup](./Hosted-Database.md) for persistent storage.

1. Install and start [Docker Desktop for Windows](https://docs.docker.com/desktop/setup/install/windows-install/) with Linux containers. In PowerShell, check that `docker compose version` and `docker info` both succeed.
2. From the HabitCheck folder, set a password for this local demo without typing it into your command history:

   ```powershell
   $credential = Get-Credential -UserName habitcheck -Message 'Enter your local HabitCheck database password'
   $env:HABITCHECK_DB_PASSWORD = $credential.GetNetworkCredential().Password
   ```

   Use a new demo password, not a personal account password. Keep it private and use the same value in future PowerShell sessions. PostgreSQL uses it to initialize the database on first startup; changing the variable later does not change an existing database password.

3. Start the database and verify a password-authenticated connection inside the container:

   ```powershell
   docker compose up -d --wait db
   docker compose exec db psql -h 127.0.0.1 -U habitcheck -d habitcheck -W -c "SELECT current_database();"
   ```

   Enter the same password when prompted. The query should return `habitcheck`. From Windows, database clients can connect to `127.0.0.1:5432`. The port is not published to other machines.

4. When finished, run `docker compose down` in the same shell. The named volume retains the database across stops. Avoid `down -v` unless you intend to erase that volume.

On another machine, copy the Compose file, supply a local password, and repeat these steps. This creates a separate database; it does not transfer your data or credentials.
