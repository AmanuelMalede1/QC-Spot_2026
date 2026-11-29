# QC Spot

Design Document

Kofi Bampoh, Amanuel Malede, and Bradley Melena

## Introduction
 Have you ever circled the stadium searching for parking while kickoff gets closer? QC Spot connects Cincinnati homeowners who have spare driveway space with fans who want to park close to Bengals, Reds, and FC Cincinnati games. QC Spot can help you:

- Browse upcoming home games and see how many spots are open.
- See spots ranked by walking distance to the stadium.
- Check the game-day weather forecast before you go.
- Reserve a space in advance and see the price before you confirm.
- List your own driveway or yard for specific game days, and set your own price.
- Rate your spot after the game

Use your Android or IOS device to find parking near the stadium, or earn money from space you are not using. Developers can also use our JSON API to show open parking in their own apps.

## Logo
![QC Spot Logo](https://github.com/AmanuelMalede1/QC-Spot_2026/blob/master/QC%20Spot/wwwroot/Images/logo_QC-Spot.png?raw=true)

## Storyboard
![QC Spot Storyboard](https://github.com/AmanuelMalede1/QC-Spot_2026/blob/master/QC%20Spot/wwwroot/Images/storyboard.png?raw=true)

1. **Index:** event search, event cards with open-space counts.
   
2. **Events/Details:** forecast panel, map, spots ranked by distance, Reserve buttons.
   
3. **Bookings/Create:** spaces, vehicle, price summary, confirm button, conflict message
   
4. **Listings/Create:** address, spaces, price, event checkboxes, photo upload with alt text
   
5. **Bookings/Index:** my bookings with status and a review button.
    
6. **Reviews/Create:** star rating and comment.

The mockups show street addresses to keep the drawing readable. The real app shows only an approximate location (for example, "400 block of Elm St") until a booking is confirmed.

## Site Pages

The live site has one page per task. Every page shares the same header, navigation, and footer (feature 007, `specs/007-multi-page-site`).

| Page | URL | What it does |
|------|-----|--------------|
| Home | `/` | Upcoming home games with weather and open-spot counts, plus the "Have a spot to share?" listing form |
| Find parking | `/Parking` | Team filter and sort, open spots with reserve forms, and Metro Biz Advisor neighborhood insights |
| Cancel | `/Cancel` | Cancel a reservation with its confirmation ID and booking email |
| Rate | `/Rate` | Rate a spot from 1 to 5 stars after the game |
| Privacy | `/Privacy` | What we collect, what is public, outside services, cookies, retention, and photo credits |

Old links such as `/?team=Reds&sort=price-asc` redirect to `/Parking` with the same filters. Photos come from Wikimedia Commons under free licenses and are credited on the Privacy page.

## Functional Requirements 

### Requirement 100.0: Browse Events

### Scenario

As a fan, I want to see upcoming home games so that I can pick the game I'm parking for.

#### Dependencies

Event schedule data are available and imported.

#### Assumptions

Only future events are shown. Times are shown in Eastern Time.

#### Examples

1.1  

**Given** the event "Bengals vs Ravens" on Sun Nov 9 at 1:00 PM exists at Paycor Stadium  

**When** I open the home page  

**Then** I should see "Bengals vs Ravens", "Sun Nov 9, 1:00 PM", and "Paycor Stadium"

1.2  

**Given** events titled "Bengals vs Ravens", "Reds vs Cubs", and "FC Cincinnati vs Orlando" exist  

**When** I search for "reds"  

**Then** I should see only "Reds vs Cubs"
 
1.3  

**Given** no event title contains "Packers"  

**When** I search for "Packers"  

**Then** I should see "No events found" and a link to show all events

1.4  

**Given** an event started yesterday  

**When** I open the home page  

**Then** I should not see that event

### Requirement 101.0: See the Game-Day Weather

#### Scenario

As a fan, I want the forecast for game time so that I know whether to bring a tent or rain gear.

#### Dependencies
 
The National Weather Service API is reachable, or a cached forecast exists.

#### Assumptions
 
NWS forecasts cover about 7 days ahead. Forecasts are cached for 1 to 3 hours.

#### Examples

2.1  

**Given** the NWS returns 54 F and a 10% chance of rain for Paycor Stadium at 1 PM Sunday  

**When** I open the event page  

**Then** I should see "54 F", "10% chance of rain", and an "Updated" time
 
2.2  

**Given** a forecast was cached 2 hours ago and the NWS returns an error  

**When** I open the event page  

**Then** I should see the cached forecast and the notice "Forecast may be out of date"
 
2.3  

**Given** no cached forecast exists and the NWS returns an error  

**When** I open the event page  

**Then** I should see "Forecast unavailable right now" and the rest of the page should still load
 
2.4  

**Given** the game is 12 days away  

**When** I open the event page  

**Then** I should see "Forecast available 7 days before the game"

### Requirement 102.0: Find the Closest Spot
 
#### Scenario
 
As a fan, I want spots sorted by distance from the stadium so that I can park close and walk less.
 
#### Dependencies
 
Listings have saved coordinates. Venue coordinates are seeded.
 
#### Assumptions
 
Distance is a straight-line (Haversine) distance in meters. The default filter is 800 m.
 
#### Examples

3.1  

**Given** listings at 150 m (412 Elm St), 320 m (88 Oak Ave), and 610 m (9 Vine Ct) from Paycor Stadium  

**When** I open the event page  

**Then** I should see them in that order
 
3.2  

**Given** a listing 1,200 m from the stadium and the default filter of 800 m  

**When** I open the event page  

**Then** I should not see that listing  

**And when** I set the filter to 1,500 m  

**Then** I should see it
 
3.3  

**Given** a listing offers 2 spaces and both are booked  

**When** I open the event page  

**Then** I should see "Sold out" and no Reserve button for that listing
 
3.4  

**Given** two listings are both 300 m away, priced $25 and $30  

**When** I open the event page  

**Then** I should see the $25 listing first

### Requirement 103.0: Reserve a Spot
 
#### Scenario
 
As a fan, I want to reserve a space in advance so that I know where I'm parking on game day.
 
#### Dependencies
 
I have an account and am logged in. The listing has spaces offered for the event.
 
#### Assumptions
 
The price is calculated on the server. Payment is a labeled simulation (or Stripe test mode).
 
#### Examples
 
4.1  

**Given** I am logged in and 412 Elm St offers 2 spaces at $30 for this event  

**When** I book 2 spaces with the vehicle "Blue Honda CR-V"  

**Then** I should see a confirmation with total $60.00  

**And** the listing should show 0 spaces left
 
4.2  

**Given** a listing has 1 space left  

**When** I request 2 spaces  

**Then** I should see "Only 1 space left" and no booking should be created
 
103.3  
**Given** Ana and Ben both open the last space on a listing  
**When** both submit within the same second  
**Then** exactly one booking should be confirmed  
**And** the other person should see "Sorry, that space was just taken."
 
4.4  


**Given** I am not logged in  

**When** I click Reserve  

**Then** I should be sent to the login page and returned to the booking form after I log in
 
4.5  

**Given** I am on the booking form  

**When** I enter 0 spaces and submit 

**Then** I should see "Enter at least 1 space" and nothing should be saved
 
### Requirement 104.0: List My Driveway
 
#### Scenario
 
As a homeowner, I want to list my driveway for specific games so that I can earn money from space I'm not using.
 
#### Dependencies
 
I am logged in as a host. The Census Geocoder is reachable.
 
#### Assumptions
 
Photos are JPG or PNG, under 5 MB, and need alt text. Addresses are in the Cincinnati area.
 
#### Examples
 
5.1 

**Given** I am logged in as a host  

**When** I submit "412 Elm St, Cincinnati, OH 45220", 2 spaces, $30, the Bengals game, and a photo described as "Gravel driveway, fits two cars"  

**Then** the listing should be saved with coordinates from the geocoder  

**And** I should see it under My Listings
 
5.2  

**Given** the geocoder finds no match for "123 Nowhere Rd"  

**When** I submit the form  

**Then** I should see "We couldn't find that address" and nothing should be saved
 
5.3  

**Given** I upload a 12 MB .exe file as my photo  

**When** I submit the form  

**Then** I should see "Photos must be JPG or PNG and under 5 MB"
 
5.4  

**Given** I upload a photo and leave the description empty  

**When** I submit the form  

**Then** I should see "Describe your photo" and nothing should be saved
 
5.5  

**Given** I enter a price of $0  

**When** I submit the form  

**Then** I should see "Price must be greater than $0"
 
### Requirement 105.0: Protect My Address
 
#### Scenario
 
As a host, I want my street address hidden until a booking is confirmed so that strangers can't find my house.
 
#### Dependencies
 
Listings store the full address and an approximate location.
 
#### Assumptions
 
The approximate location is the block, for example "400 block of Elm St".
 
#### Examples
 
6.1  

**Given** I am a guest with no booking at 412 Elm St  

**When** I view the listing  

**Then** I should see "400 block of Elm St" and not "412 Elm St"
 
6.2  

**Given** I have a confirmed booking at 412 Elm St  

**When** I open My Bookings  

**Then** I should see the full address "412 Elm St"
 
6.3  

**Given** my booking was cancelled  

**When** I open My Bookings 

**Then** I should not see the full address
 
### Requirement 106.0: Review a Spot
 
#### Scenario
 
As a fan, I want to rate my parking experience so that other fans know which spots are good.
 
#### Dependencies
 
I have a completed booking.
 
#### Assumptions
 
Ratings are 1 to 5 stars. There is one review per booking.
 
#### Examples
 
7.1  

**Given** my booking for "Reds vs Cubs" is Completed  

**When** I submit 4 stars and "Easy to find, 3 minute walk"  

**Then** the review should appear on the 88 Oak Ave listing
 
7.2  

**Given** my booking is Confirmed and the game has not happened yet  

**When** I open My Bookings  

**Then** I should not see a "Leave a review" button
 
7.3  

**Given** I already reviewed a booking  

**When** I try to review it again  

**Then** I should see "You've already reviewed this booking."
 
7.4  

**Given** I am on the review form  

**When** I submit a rating of 6 

**Then** I should see "Rating must be 1 to 5" and nothing should be saved
 
## Data Sources

[National Weather Service forecast](https://www.weather.gov/documentation/services-web-api) 

[U.S. Census Geocoder](https://geocoding.geo.census.gov/geocoder/Geocoding_Services_API.html) 

[MLB Stats API](https://statsapi.mlb.com/api/v1/schedule?sportId=1&teamId=113&startDate=2026-07-01&endDate=2026-07-31&gameType=R) 

[Bengals Stats API](https://site.api.espn.com/apis/site/v2/sports/football/nfl/teams/cin/schedule)

[FC Cincinnati Stats API](https://site.api.espn.com/apis/site/v2/sports/soccer/usa.1/teams/18267/schedule)

## Developer Feeds

QC Spot publishes its data as REST/JSON, each feed with a JSON Schema (draft 2020-12). Both are linked under "For developers" in the site footer.

| Feed | URL | JSON Schema |
|------|-----|-------------|
| Open parking spots (closest first) | `/open-spots.json` | [`/schemas/open-spots.json`](QC%20Spot/wwwroot/schemas/open-spots.json) |
| Neighborhood insights (from Metro Biz Advisor) | `/neighborhood-insights.json` | [`/schemas/neighborhood-insights.json`](QC%20Spot/wwwroot/schemas/neighborhood-insights.json) |

In the open spots feed, `game.team` is a number: 0 = Bengals, 1 = Reds, 2 = FC Cincinnati. `game.displayTeam` has the readable name. Automated tests check the real feed against its schema, so the two stay in sync.

## Database
 
QC Spot stores its data in **Azure SQL Database** (free serverless tier, overage billing disabled), accessed with **Entity Framework Core** migrations. The instructor approved using Azure SQL instead of the MySQL In App database.

| Item | Value |
| --- | --- |
| Server / database | `qc-spot-pro-server` / `QC-Spot-Database` (West US 3) |
| App that uses it | `QC-Spot-App` (Azure App Service) |
| Connection | Azure Service Connector with the app's managed identity, so there is no password in code or configuration. It sets the `AZURE_SQL_CONNECTIONSTRING` app setting. |
| Schema | EF Core migrations in `QC Spot/Data/Migrations`, applied with `Database.Migrate()` when the app starts |
| Deployment | GitHub Actions deploys every push to `master`; the app applies any new migration on its next start |

### Tables

| Table | Fields | Relationships and rules |
| --- | --- | --- |
| Listings | Id, HomeownerName, Address, TotalSpaces, ReservedSpaces, WalkingDistance, HomeGameId, PricePerSpot | `ReservedSpaces` is a concurrency token, so two fans can't both reserve the last space; indexed on HomeGameId |
| Reservations | Id, ListingId, FanName, Email, LicensePlate, PriceAtConfirmation, CreatedAt, RatingSubmitted, IsCanceled | FK to Listings |
| Ratings | Id, ReservationId, ListingId, Stars (1 to 5), CreatedAt | FKs to Reservations and Listings; unique on ReservationId (one rating per reservation) |
| __EFMigrationsHistory | MigrationId, ProductVersion | Created by EF Core to track applied migrations |

Home games (Bengals, Reds, FC Cincinnati) and their weather come from the seeded catalog in `QC Spot/Services/SeededHomeGameCatalog.cs`, not the database. Each game has a fixed ID so saved listings stay linked to it after a restart.

### Running without a database

When no connection string is configured (local runs, the test suite, and the `QC-Spot-Test` deployment), the app uses the in-memory store instead. To run locally against SQL Server, set `ConnectionStrings:QcSpot`, for example with user secrets.

### Changing the schema

```powershell
dotnet tool restore
dotnet ef migrations add <MigrationName> --project "QC Spot/QC Spot.csproj" --output-dir Data/Migrations
```

Commit the new migration files. The deployed app applies them the next time it starts.

### Verifying persistence

1. List a spot on the live site.
2. Restart `QC-Spot-App` in the Azure portal and reload the site. The spot is still there.
3. In the portal, open `QC-Spot-Database` → **Query editor** and run `SELECT * FROM Listings;` to see the saved row.

## Scrum Roles

- DevOps/Product Owner/Scrum Master: Kofi Bampoh
- Frontend Developer: Bradley Melena
- Integration Developer: Amanuel Malede
- Database/Booking Developer: Amanuel Malede

## Weekly Meeting

Monday at 4 PM on Teams

Meeting Information [IS 7012 Project](https://teams.microsoft.com/meet/2413809867518453?p=jGMLcvt64DqAPlbtY0)









