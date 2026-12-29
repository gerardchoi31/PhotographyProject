# Gallery

The "Our photographers" section of the dashboard. It shows each photographer's stored pictures, name and location, with their own Book now link.

| Entry point | Result | Code |
|---|---|---|
| `/` | The gallery section | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/pictures/{token}` | One image | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- Pictures from the photographer in `Gallery:ExcludedPhotographerId` are left out (Owner request). `GalleryService` passes the ID, covered by `GetPhotographers_excludes_the_configured_photographer`. The filter itself is in `PictureRepository` and is not tested.
- Only pictures with `ImageData` are listed. Enforced in `PictureRepository`; not tested.
- Pictures are ordered by photographer ID, then picture ID. Enforced in `PictureRepository`; not tested.
- A photographer has one card with all their pictures. Test: `GetPhotographers_lists_each_photographer_once_with_all_their_pictures`. A photographer without a picture has no card but can be chosen on `/Book`.
- Each picture is half the width of the column, centred, with a 4:3 shape, on every screen (Owner request). Several pictures are stacked. Set in `site.css`; not tested.
- The caption is the photographer's name, with their location below it. `Title` is used only as alt text, with "Picture by {name}" when it is empty.
- The name links to the photographer's Facebook page, from `Photographers.FacebookAccount` (Owner request). Only an https address on facebook.com becomes a link; with anything else, or nothing, the name is plain text. The rule is `FacebookAddress`. Test: `GetPhotographers_links_only_to_facebook_when_an_address_is_stored`.
- The photographer's location, from `Photographers.Location`, is plain text below the name, outside the Facebook link (Owner request). Hidden text before it says "Location:" for screen readers. Tests: `Location_is_shown_when_the_photographer_has_one`, `Location_is_encoded_when_it_holds_html`.
- The location is trimmed, and nothing is shown when it is missing or only spaces. The rule is `OptionalText`, which the booking form and the frequently asked questions also use. Tests: `GetPhotographers_gives_the_trimmed_location_when_one_is_stored`, `Location_is_left_out_when_the_photographer_has_none`.
- A long location wraps, and the Book now links in a row line up even when only some photographers have a location. Set in `site.css`; not tested.
- Each photographer has a Book now link tied to their photographer ID (Owner request). It goes to `/Book?photographerId={token}`, and hidden text names the photographer for screen readers. Test: `Picture_and_booking_links_work`. The hidden text is not tested.
- With no pictures, "No pictures to show yet." and one general link to `/Book` appear instead. Not tested.
- The token is the encrypted picture ID; see "IDs in addresses" in `architecture.md`. Anything else in its place returns 404. Test: `Picture_is_not_found_when_the_token_is_bad`.
- `/pictures/{token}` returns 404 for a missing picture or unsupported data. Tests: `GetImage_returns_null_when_the_picture_is_missing`, `GetImage_returns_null_when_the_data_is_not_an_image`.
- JPEG, PNG, GIF and WebP are supported. Test: `GetImage_detects_the_content_type`.

## Deliberate choices

- The type is detected from the leading bytes because the database stores no content type. Source: comment in `ImageContentType.cs`.
- Images are sent with `Cache-Control: no-cache` and an ETag, so a replaced image shows up straight away. Test: `Picture_is_sent_once_and_then_only_confirmed_when_it_is_unchanged`. A longer cache time would break that. Source: comment in `PictureEndpoints.cs`.
- A picture keeps its address while the site runs, because browsers find their copy by address. Source: comment in `LinkTokens.cs`.
- Listing must not load `ImageData`. Source: comment in `IPictureRepository.cs`.

## Known gaps

- The exclusion applies only to the list. The site never links to the excluded photographer's images, but `/pictures/{token}` does not refuse them, for example from a link made before the setting changed.
- Each image request reads the whole image from the database and hashes it, even when the answer is 304.
- An address that cannot be used is ignored without a message, and no page edits it: it is entered in the database.
- No page edits the location: it is entered in the database.
- There is no paging or limit on the number of pictures.
- The picture endpoint's `X-Content-Type-Options` header has no automated test.

## Open questions

- Why is photographer 1 left out of the gallery?
- Should `/pictures/{token}` also refuse the excluded photographer's images?
