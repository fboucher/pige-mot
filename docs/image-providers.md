# Stock Image Provider Review: Pexels vs. Pixabay

> **Disclaimer:** This document is a technical and policy summary based on each provider's publicly accessible documentation and help pages as read on **2026-12-24**. **It is not legal advice.** Before creating an account, accepting terms, or automating image downloads, review the full Terms of Service and License pages directly in a browser.

## Recommendation

**Use Pixabay** for Pige-Mot's admin image search and approval workflow (issue #16), after completing a quick browser check of Pixabay's full Terms of Service and Content License Summary (which returned HTTP 403 to automated fetches; see [Open Questions](#open-questions)).

Why Pixabay over Pexels:

1. **Pexels is currently closed to new API keys.** Pexels' official Help Center explicitly states: *"New API key issuance is currently paused"* ([How do I get an API key?](https://help.pexels.com/hc/en-us/articles/900004904026-How-do-I-get-an-API-key), read 2026-12-24). Rate-limit increases are also paused. Without an existing key, Pexels cannot be integrated today.
2. **Pixabay's storage rule matches Pige-Mot's architecture.** Pixabay's API documentation explicitly forbids permanent hotlinking and instructs apps to download chosen images to their own server: *"If you intend to use the images, please download them to your server first"* ([Pixabay API Documentation](https://pixabay.com/api/docs/), read 2026-12-24). That aligns directly with Pige-Mot storing 4 manually approved photos per day on a backed-up server volume for `simple-user` and a few signed-in players.
3. **Pixabay's API attribution request avoids game spoilers.** Pixabay's API documentation asks apps to show where images come from *"whenever search results are displayed"* ([Pixabay API Documentation](https://pixabay.com/api/docs/), read 2026-12-24). In Pige-Mot, search results appear only in the admin picker, so displaying Pixabay attribution there (plus per-photo credits after a puzzle is solved and on a credits page) satisfies the request without leaking the puzzle word.
4. **Pixabay natively supports French search (`lang=fr`)**, is free, and its default rate limit (100 requests / 60 seconds) easily covers ~4 manually approved photos per day once 24-hour response caching is in place.

---

## Comparison Table

All sources below were read on **2026-12-24**. Several legal/documentation URLs returned **HTTP 403** to automated HTTP requests (likely bot protection) and are marked explicitly rather than guessed.

| Question | Pixabay | Pexels |
| --- | --- | --- |
| **1. Permanent storage on our own server?** | **Yes — required** for used images (permanent hotlinking is forbidden; download to your server first). [API Docs](https://pixabay.com/api/docs/) (2026-12-24). *Full Terms/License blocked (HTTP 403).* | **Likely yes for normal app use, but unverified in full API docs/Terms** (both HTTP 403). Help Center confirms downloaded photos can continue to be used for free, while banning bulk/systematic copying. [Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions), [Deletion FAQ](https://help.pexels.com/hc/en-us/articles/360042795973-How-do-I-delete-photos-or-videos-I-ve-uploaded) (2026-12-24). |
| **2. Automated/bulk download limits; does ~4 photos/day fit?** | **Yes, fits.** *"Systematic mass downloads are not allowed"* and the API is *"made for real human requests."* Four hand-approved photos/day is human-driven and low volume. [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **Yes, fits.** Terms prohibit *"bulk, large-scale, or systematic copying"* and scraping/data mining. Four hand-approved photos/day is not bulk copying. [Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions) (2026-12-24). |
| **3. Required credit & placement (spoiler-safe for a guessing game)?** | API docs ask to show where images are from *"whenever search results are displayed"* (admin picker). License-level credit rules could not be read directly (HTTP 403). Avoid exposing `pageURL` before solving (slug contains descriptive tags). [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | General license: credit not mandatory. API Help Center asks to credit photographers when possible or show *"Powered by Pexels."* For user-selected images, Help Center notes attribution is usually only needed in the search flow; full API guidelines blocked (HTTP 403). Avoid exposing `photo.url` before solving (slug contains descriptive words). [Credit FAQ](https://help.pexels.com/hc/en-us/articles/900005851903-How-should-I-give-credit-Can-I-use-your-logo), [Wallpaper FAQ](https://help.pexels.com/hc/en-us/articles/4405588861721-Can-I-use-the-API-as-a-wallpaper-app) (2026-12-24). |
| **4. Load search results directly? Must responses be cached?** | **Yes** (temporary display of search URLs is allowed; `webformatURL` expires after 24 h). **Caching is mandatory:** *"requests must be cached for 24 hours."* [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **Yes** (search URLs can be used short-term). **Caching is recommended** (24 hours suggested to save quota); whether full API docs make it mandatory is unverified (HTTP 403). [Rate limit tips](https://help.pexels.com/hc/en-us/articles/900006470063-What-steps-can-I-take-to-avoid-hitting-the-rate-limit) (2026-12-24). |
| **5. Rate limits & cost** | **Free.** **100 requests / 60 seconds** per API key (higher limits available on request if properly implemented). Max 500 accessible hits per query (`per_page` 3–200). [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **Free.** **200 requests / hour** and **20,000 requests / month** per key. Unlimited tier is normally free, but **rate-limit increases are currently paused.** [Free API FAQ](https://help.pexels.com/hc/en-us/articles/47677890260761-Is-the-Pexels-API-free-to-use), [Unlimited FAQ](https://help.pexels.com/hc/en-us/articles/900005852323-How-do-I-get-unlimited-requests) (2026-12-24). |
| **6. Can a new developer get an API key today?** | **Yes** (API docs direct developers to log in / sign up to view their key; no pause notice). Higher-res `fullHDURL`/`imageURL` require separate approval, but `largeImageURL` (1280 px) is included by default. [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **No.** Verified on Pexels' Help Center: *"New API key issuance is currently paused."* [Get API key FAQ](https://help.pexels.com/hc/en-us/articles/900004904026-How-do-I-get-an-API-key) (2026-12-24). |
| **7. Any rule prohibiting this app or treating it as copying the service?** | Nothing in API docs prohibits a private word game, **but** full Terms/License returned HTTP 403 and must be checked in a browser. [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **No.** Bans competing stock libraries, wallpaper/gallery apps, standalone distribution, and ML/AI training. A word game uses photos to enhance a distinct experience, not copy Pexels. [Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions), [Wallpaper FAQ](https://help.pexels.com/hc/en-us/articles/4405588861721-Can-I-use-the-API-as-a-wallpaper-app) (2026-12-24). |
| **8. French search support?** | **Yes** (`lang=fr` on `GET https://pixabay.com/api/`). [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **Yes** (`locale=fr-FR` on `GET https://api.pexels.com/v1/search`). [Search language FAQ](https://help.pexels.com/hc/en-us/articles/47678194141337-Can-I-change-the-search-language-when-using-the-Pexels-API) (2026-12-24). |
| **9. What if an author removes a photo or terms change?** | **Blocked / unverified.** API docs do not cover author takedowns or legal term changes (only that they try to give notice before breaking API schema changes). `service/terms/` and `service/license-summary/` returned HTTP 403. [API Docs](https://pixabay.com/api/docs/) (2026-12-24). | **Author removal:** already-downloaded photos remain usable (*"The Pexels License cannot be revoked"*). **Terms change:** material updates are announced on-site and/or by email, but full Terms returned HTTP 403 so retroactive effect is unverified. [Deletion FAQ](https://help.pexels.com/hc/en-us/articles/360042795973-How-do-I-delete-photos-or-videos-I-ve-uploaded), [2024 Update](https://help.pexels.com/hc/en-us/articles/22114560160409-Terms-Policy-Update-2024) (2026-12-24). |

---

## Detailed Findings

### Accessibility Note (Pages Blocked on 2026-12-24)

During this review, direct automated HTTP GET requests returned **HTTP 403** on the following official pages:

- **Pixabay:** `https://pixabay.com/service/terms/`, `https://pixabay.com/service/license-summary/`, `https://pixabay.com/service/license/`, `https://pixabay.com/service/faq/`
- **Pexels:** `https://www.pexels.com/api/`, `https://www.pexels.com/api/documentation/`, `https://www.pexels.com/terms-of-service/`, `https://www.pexels.com/license/`

The findings below rely **only** on the official pages that returned HTTP 200 and could be read directly on **2026-12-24**: `https://pixabay.com/api/docs/` and the official Pexels Help Center (`https://help.pexels.com/hc/en-us`). Wherever a blocked page is needed to confirm a legal detail, that gap is explicitly noted.

### 1. Permanent Storage on Our Own Server

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): Under *Hotlinking*, Pixabay states that returned URLs may only be used temporarily to display search results and that *"permanent hotlinking of images (using Pixabay URLs in your app) is not allowed. If you intend to use the images, please download them to your server first."* Default responses include `previewURL` (max 150 px), `webformatURL` (max 640 px, *"URL valid for 24 hours"*), and `largeImageURL` (max 1280 px). Full-resolution `fullHDURL` (1920 px) and `imageURL` (original) require approval for full API access. Because `pixabay.com/service/terms/` and `pixabay.com/service/license-summary/` returned HTTP 403, confirm in a browser that no separate storage restriction applies.
- **Pexels** ([Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions), [Deletion FAQ](https://help.pexels.com/hc/en-us/articles/360042795973-How-do-I-delete-photos-or-videos-I-ve-uploaded), read 2026-12-24): The Help Center confirms that downloaded photos can continue to be used for free, while prohibiting *"bulk, large-scale, or systematic copying"* and compiling content to build a competing service or ML/AI dataset. Because `pexels.com/api/documentation/` and `pexels.com/terms-of-service/` returned HTTP 403, we could not verify whether Pexels' API documentation has an explicit clause about downloading vs. hotlinking API-returned URLs.

### 2. Automated or Bulk Downloads (~4 Photos/Day)

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): Under *Rate Limit*, Pixabay states: *"Also, the API is made for real human requests; do not send lots of automated queries. Systematic mass downloads are not allowed."* In Pige-Mot, an admin interactively searches and hand-approves 4 photos per puzzle (~4/day, ~120/month). This is human-initiated and far removed from automated scraping or mass downloading.
- **Pexels** ([Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions), read 2026-12-24): Prohibits *"bulk, large-scale, or systematic copying unless explicit permission has been granted"* and automated data extraction/scraping (explicitly for ML/AI). Manually selecting ~4 photos/day fits within normal use.

### 3. Attribution / Credit & Spoiler-Safe Placement

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): Under *Free Images*, Pixabay writes: *"If you make use of the API, show your users where the images and videos are from, whenever search results are displayed. That's the one thing we kindly request in return for free API usage."*
  - **Spoiler consideration:** Pixabay's `pageURL` embeds descriptive words/tags (e.g., `https://pixabay.com/en/blossom-bloom-flower-195893/`), and responses include a `tags` string. Neither `pageURL` nor `tags` should be rendered or sent to the browser before a puzzle is solved.
  - **Placement:** Showing Pixabay attribution on the admin search screen directly addresses *"whenever search results are displayed."* Showing per-photo contributor credit (`user`, profile URL `https://pixabay.com/users/{USERNAME}-{ID}/`, and `pageURL`) **after the puzzle is solved** and/or on a **credits page** avoids spoiling the puzzle. Because `pixabay.com/service/license-summary/` returned HTTP 403, confirm in a browser whether the Content License itself has any mandatory attribution cases.
- **Pexels** ([License FAQ](https://help.pexels.com/hc/en-us/articles/360042295174-What-is-the-license-of-the-photos-and-videos-on-Pexels), [Photographer credit FAQ](https://help.pexels.com/hc/en-us/articles/360042790533-What-s-the-appropriate-way-to-give-credit-to-the-photographer), [API credit & logo FAQ](https://help.pexels.com/hc/en-us/articles/900005851903-How-should-I-give-credit-Can-I-use-your-logo), [Wallpaper FAQ](https://help.pexels.com/hc/en-us/articles/4405588861721-Can-I-use-the-API-as-a-wallpaper-app), [Media details FAQ](https://help.pexels.com/hc/en-us/articles/47677748516121-Are-media-details-and-statistics-available-through-the-API), read 2026-12-24):
  - Under the general Pexels License, attribution is *"not mandatory, but very much appreciated and encouraged!"*
  - For API integrations, Pexels asks developers to *"always credit our photographers when possible (e.g. 'Photo by John Doe on Pexels' with a link to the photo page on Pexels)"* or use a text link (*"Powered by Pexels"*). Attribution to both Pexels and contributors is mandatory if applying for unlimited API calls.
  - In the Wallpaper FAQ, Pexels draws a useful distinction: *"Usually if the user is selecting their own image within a program, the attribution to Pexels and the photographers only needs to be in the search flow, not the final output. If the images are automatically served to the user without any alteration (eg. as a background or screensaver), the attribution must be worked into the display."*
  - **Spoiler consideration:** Pexels' `photo.url` also contains a descriptive slug (the Media Details FAQ notes you can extract a basic title from the end of `photo.url`), so it must not be exposed before a puzzle is solved. Because `pexels.com/api/documentation/#guidelines` returned HTTP 403, whether deferred credit (post-solve or credits page) satisfies Pexels' full API guidelines is **unclear** without reading that page.

### 4. Loading Search Results Directly & Caching Requirements

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24):
  - Search thumbnails/previews (`previewURL`, `webformatURL`) *"may be used for temporarily displaying search results."*
  - **Caching is mandatory:** *"To keep the Pixabay API fast for everyone, requests must be cached for 24 hours."*
- **Pexels** ([Rate limit tips](https://help.pexels.com/hc/en-us/articles/900006470063-What-steps-can-I-take-to-avoid-hitting-the-rate-limit), read 2026-12-24):
  - Pexels recommends caching API responses (*"URLs to our content returned from the API should not change over the short term... 24 hours is a good amount of time to cache responses for"*). Whether the full API documentation states caching as mandatory could not be verified (HTTP 403).

### 5. Rate Limits & Cost

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24):
  - **Cost:** Free.
  - **Rate limit:** Up to **100 requests per 60 seconds**, tied to the API key (not IP). Exposed via `X-RateLimit-Limit`, `X-RateLimit-Remaining`, and `X-RateLimit-Reset` headers; exceeding the limit returns HTTP `429` with plain-text `"API rate limit exceeded"`. Higher limits can be requested if the API is implemented properly.
  - **Pagination cap:** Up to 500 accessible images per query (`totalHits`), `per_page` from `3` to `200` (default `20`).
- **Pexels** ([Free API FAQ](https://help.pexels.com/hc/en-us/articles/47677890260761-Is-the-Pexels-API-free-to-use), [Remaining requests FAQ](https://help.pexels.com/hc/en-us/articles/900005368726-How-do-I-see-how-many-requests-I-have-remaining), [Unlimited requests FAQ](https://help.pexels.com/hc/en-us/articles/900005852323-How-do-I-get-unlimited-requests), [Higher limits FAQ](https://help.pexels.com/hc/en-us/articles/900005851863-Do-I-have-to-pay-for-higher-limits), read 2026-12-24):
  - **Cost:** Free (including higher limits when open).
  - **Rate limit:** **200 requests per hour** and **20,000 requests per month** by default. Exposed via `X-Ratelimit-Limit`, `X-Ratelimit-Remaining`, and `X-Ratelimit-Reset` on `200 OK` responses (note: `X-Ratelimit-Reset` is not included on `429` responses).
  - **Limit increases paused:** Both FAQs state *"API rate limit increases are currently paused."*

### 6. Can a New Developer Get an API Key Today?

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): **Yes, according to the API documentation.** There is no pause notice; the `key` parameter section says *"Please login to see your API key here."* (No account was created or tested during this research.) Full-resolution `fullHDURL`/`imageURL`/`vectorURL` fields require requesting *"full API access,"* while `largeImageURL` (up to 1280 px) is available by default.
- **Pexels** ([Get API key FAQ](https://help.pexels.com/hc/en-us/articles/900004904026-How-do-I-get-an-API-key), updated 2026-12-24, read 2026-12-24): **No — confirmed paused on Pexels' own site.** The top of the article states: *"New API key issuance is currently paused."* (The key request page `https://www.pexels.com/api/key` returned HTTP 403 to automated fetch.)

### 7. App Restrictions & "Copying the Service"

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): The API documentation itself does not list app-category bans beyond prohibiting permanent hotlinking, excessive automated queries, and systematic mass downloads. Because `pixabay.com/service/terms/` and `pixabay.com/service/license-summary/` returned HTTP 403, verify in a browser that no clause restricts word games or private web apps.
- **Pexels** ([Terms summary](https://help.pexels.com/hc/en-us/articles/900005880463-What-are-the-Terms-and-Conditions), [Similar marketplace FAQ](https://help.pexels.com/hc/en-us/articles/900005851943-I-have-a-similar-marketplace-or-photo-library-to-Pexels-can-I-use-the-API-to-add-your-images), [Wallpaper FAQ](https://help.pexels.com/hc/en-us/articles/4405588861721-Can-I-use-the-API-as-a-wallpaper-app), [Rules FAQ](https://help.pexels.com/hc/en-us/articles/360042332714-What-are-the-rules-for-using-Pexels-photos-or-videos), read 2026-12-24):
  - Prohibits copying Pexels' core functionality (competing stock libraries, image galleries, wallpaper apps), selling/distributing content *"Standalone"*, and training ML/AI models.
  - States the core test clearly: *"The Pexels API is intended to enhance your user experience, not be the user experience."* Pige-Mot uses 4 curated images as clues in a French word game, not as a photo browser or standalone image distributor, so it would not be copying the service.
  - Content rules also prohibit depicting identifiable people in an offensive/bad light, implying endorsement by depicted people or brands, or using photos of people in a political context.

### 8. French Search Support

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): **Supported.** Pass `lang=fr` to `GET https://pixabay.com/api/` (accepted values include `fr`; default is `en`).
- **Pexels** ([Search language FAQ](https://help.pexels.com/hc/en-us/articles/47678194141337-Can-I-change-the-search-language-when-using-the-Pexels-API), read 2026-12-24): **Supported.** Pass `locale=fr-FR` to `GET https://api.pexels.com/v1/search` (default is `en-US`).

### 9. Author Removal & Terms Changes

- **Pixabay** ([API Docs](https://pixabay.com/api/docs/), read 2026-12-24): **Unverified due to HTTP 403 on legal pages.** The API documentation does not explain what happens to already-downloaded photos if a contributor deletes them or if Pixabay changes its Terms/Content License (it only states Pixabay will try to notify developers before removing JSON keys or adding required API parameters). Check `https://pixabay.com/service/terms/` and `https://pixabay.com/service/license-summary/` directly in a browser before relying on long-term archival rights.
- **Pexels** ([Deletion FAQ](https://help.pexels.com/hc/en-us/articles/360042795973-How-do-I-delete-photos-or-videos-I-ve-uploaded), [Permissions FAQ](https://help.pexels.com/hc/en-us/articles/17635007931673-Do-I-need-certain-permissions-when-sharing-my-work), [2024 Terms Update](https://help.pexels.com/hc/en-us/articles/22114560160409-Terms-Policy-Update-2024), read 2026-12-24):
  - **Author removal:** Explicitly permitted to keep using already-downloaded photos: *"if someone has already downloaded the photo or video they can continue using it for free. The Pexels License cannot be revoked."* (Caveat: if a photo is removed because the uploader lacked third-party copyright/trademark/model rights, continuing to use it still carries third-party infringement risk.)
  - **Terms changes:** Pexels states that material changes to the Terms are communicated via the Pexels site and/or email. Because `https://www.pexels.com/terms-of-service/` returned HTTP 403, we could not verify the exact wording on whether future term changes affect previously downloaded content.

---

## Rules the App Must Follow (Pixabay Implementation)

When implementing issue #16 with Pixabay, Pige-Mot should follow these rules:

1. **Keep the API key server-side only.** Never send the Pixabay API key to the browser; all `https://pixabay.com/api/` search calls must be made from the Blazor server.
2. **Cache every search response for at least 24 hours.** Normalize queries (e.g., trim/lowercase `q`, `lang=fr`, `image_type=photo`, `safesearch=true`, `page`, `per_page`) and store the JSON response in a server-side cache (database or persistent cache so container restarts don't drop it) for 24 hours.
3. **Never permanently hotlink Pixabay URLs.** Use `previewURL` or `webformatURL` only to render temporary search results in the admin picker. When the admin approves a photo, the server must download the image file (`largeImageURL`, up to 1280 px, or `webformatURL` 640 px) to Pige-Mot's `images` volume and serve it to players exclusively from Pige-Mot's own server.
4. **Show Pixabay attribution in the admin search UI, and keep gameplay spoiler-free.**
   - Display a clear *"Images provided by Pixabay"* notice/link on the admin search results screen (fulfilling *"whenever search results are displayed"*).
   - Store for every approved image: `provider` (`pixabay`), provider photo `id`, `pageURL`, contributor `user` and `user_id` (profile URL `https://pixabay.com/users/{user}-{user_id}/`), license note (`Pixabay Content License`), and download date.
   - **Do not** expose `pageURL`, `tags`, original filenames, or contributor captions in HTML, JSON, or image URLs before a puzzle is solved — serve approved photos by opaque local IDs (e.g., UUID) so the puzzle answer is never leaked.
   - Show the stored photo credits (author + link to Pixabay) **after the puzzle is solved** and/or on a dedicated **Credits** page.
5. **Respect rate limits and human-driven usage.** Only query Pixabay on explicit admin search actions (no search-as-you-type without debouncing/submit, no background bulk fetching). Monitor `X-RateLimit-Remaining` and handle HTTP `429` gracefully using `X-RateLimit-Reset`.
6. **Use `lang=fr`, `image_type=photo`, and `safesearch=true`** by default for French puzzle searches, and review images manually during approval to avoid visible trademarks, logos, or sensitive depictions of identifiable people.

---

## Open Questions

1. **Browser verification of Pixabay's full legal pages (required before signup):** Because `https://pixabay.com/service/terms/`, `https://pixabay.com/service/license-summary/`, and `https://pixabay.com/service/faq/` returned HTTP 403 to automated requests on 2026-12-24, the maintainer should open them in a regular browser before creating a Pixabay account to confirm:
   - Whether the Pixabay Content License is explicitly irrevocable/perpetual for already-downloaded photos if an author later removes a photo or Pixabay updates its terms.
   - Whether attribution on final published puzzle images is strictly optional under the Content License (beyond the API doc's request to credit Pixabay on search results).
   - Whether any clause restricts private web games, archiving, or server-side backups of downloaded images.
2. **Image resolution tier:** Default Pixabay API keys provide `largeImageURL` (up to 1280 px) and `webformatURL` (640 px), which should be plenty for a 4-photo grid. Confirm whether we ever need to request "full API access" for `fullHDURL` (1920 px) / `imageURL`, or stick with `largeImageURL` / `webformatURL`.
3. **Player-facing credit placement:** Confirm whether credits for solved puzzles should appear on the post-solve modal/screen, on a separate `/credits` page, or both (while staying hidden until solved).
4. **Fallback if Pixabay terms turn out to have a blocker:** Since Pexels new API key issuance is currently paused, if the browser check of Pixabay's Terms reveals an unexpected restriction, we would either need to wait for Pexels to reopen keys, keep manual upload only, or evaluate another stock provider (e.g., Wikimedia Commons / Openverse / Unsplash).
