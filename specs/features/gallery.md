# Gallery

The "Our photographers" section of the dashboard. It shows stored pictures with each photographer's name, followed by a Book now link.

| Entry point | Result | Code |
|---|---|---|
| `/` | The gallery section | `src/BadCousins.Web/Pages/Dashboard.cshtml` |
| `/pictures/{id}` | One image | `src/BadCousins.Web/Endpoints/PictureEndpoints.cs` |

## Rules

- Pictures from the photographer in `Gallery:ExcludedPhotographerId` are left out (Owner request). `GalleryService` passes the ID, covered by `GetPictures_excludes_the_configured_photographer`. The filter itself is in `PictureRepository` and is not tested.
- Only pictures with `ImageData` are listed. Enforced in `PictureRepository`; not tested.
- Pictures are ordered by photographer ID, then picture ID. Enforced in `PictureRepository`; not tested.
- The caption is the photographer's name. `Title` is used only as alt text, with "Picture by {name}" when it is empty.
- One Book now link follows all the pictures (Owner request). With no pictures, "No pictures to show yet." appears and the link stays.
- `/pictures/{id}` returns 404 for a missing picture or unsupported data. Tests: `GetImage_returns_null_when_the_picture_is_missing`, `GetImage_returns_null_when_the_data_is_not_an_image`.
- JPEG, PNG, GIF and WebP are supported. Test: `GetImage_detects_the_content_type`.

## Deliberate choices

- The type is detected from the leading bytes because the database stores no content type. Source: comment in `ImageContentType.cs`.
- Images are sent with `Cache-Control: no-cache` and an ETag, so a replaced image shows up straight away. A longer cache time would break that. Source: comment in `PictureEndpoints.cs`.
- Listing must not load `ImageData`. Source: comment in `IPictureRepository.cs`.

## Known gaps

- The exclusion applies only to the list. `/pictures/{id}` still serves the excluded photographer's images to anyone who knows the ID.
- Each image request reads the whole image from the database and hashes it, even when the answer is 304.
- There is no paging or limit on the number of pictures.
- The picture endpoint's headers and 304 response have no automated test.

## Open questions

- Why is photographer 1 left out of the gallery?
- Should `/pictures/{id}` also refuse the excluded photographer's images?
