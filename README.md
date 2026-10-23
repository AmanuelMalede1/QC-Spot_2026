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

**Given** the NWS returns 54 F and a 10% chance of rain for Paycor Stadium at 1 PM Sunday

**When** I open the event page  

**Then** I should see "54 F", "10% chance of rain", and an "Updated" time

1.2  

**Given** a forecast was cached 2 hours ago and the NWS returns an error 

**When** I open the event page  

**Then** I should see the cached forecast and the notice "Forecast may be out of date"
 
1.3  
**Given** no cached forecast exists and the NWS returns an error  

**When** I open the event page  

**Then** I should see "Forecast unavailable right now" and the rest of the page should still load
 
1.4  

**Given** the game is 12 days away 

**When** I open the event page  

**Then** I should see "Forecast available 7 days before the game"
 

