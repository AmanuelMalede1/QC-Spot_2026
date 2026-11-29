# Quickstart: Multi-Page Site Layout

1. Run the app from `QC Spot`:

   ```powershell
   dotnet run --launch-profile http
   ```

   With no connection string, it uses the in-memory store.
2. Open http://localhost:5260/. You should see the games and the "Have a spot to share?" form. The header shows five links, with Home marked as current.
3. List a spot at `801 Plum St, Cincinnati, OH`. You land on `/Parking` with the success message, and the new spot is in the list.
4. Reserve the spot. You get a confirmation ID with links to Cancel and Rate.
5. On `/Cancel`, enter the ID and email. Expect: "Your parking reservation has been canceled."
6. On `/Rate`, an unknown ID shows an error. A valid ID after the game saves the rating.
7. Open `/?team=Reds&sort=price-asc`. You are redirected to `/Parking?sort=price-asc&team=Reds`.
8. Open `/Privacy`. It covers data, services, cookies, retention, contact and photo credits.
9. Resize the window to 375 px wide. The menu button shows the same links, and the text stays readable over the hero photo.
10. Run the tests from the solution folder. All of them should pass:

    ```powershell
    dotnet test
    ```
