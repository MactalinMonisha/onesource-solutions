# OneSource Solutions

Full-stack sales/catalog site for OneSource Solutions Limited (ICT company - TIMS, eTIMS, POS, IT, Security).

## Structure

- `web/` — Static frontend (React via in-browser Babel, no build step). `index.html` is the entire site.
- `api/` — ASP.NET Core Web API (.NET) backend with PostgreSQL, providing product/category CRUD, image upload, and JWT-based admin authentication.

## Backend setup (`api/`)

1. Requires .NET SDK and a PostgreSQL database.
2. Set `ConnectionStrings__DefaultConnection` to your PostgreSQL connection string. Do not put database credentials in the tracked `appsettings.json`. For a local PowerShell session:
   ```powershell
   $env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=onesource_db;Username=postgres;Password=<your-password>"
   ```
   Set `Jwt:Key` to a long random secret used to sign login tokens, and configure `AllowedOrigins` with the URL(s) where the frontend is hosted.
3. Run:
   ```
   cd api
   dotnet restore
   dotnet run
   ```
   On first run, the app auto-applies EF Core migrations and seeds:
   - Product categories & sample products
   - An admin user named `admin`. Local development uses the password `Admin@123` unless `ADMIN_PASSWORD` is set. On a live server you must set `ADMIN_PASSWORD` (12 characters or more); on restart it also replaces the old default password if an account still uses it.
4. Outside Development the API refuses to start with the `Jwt:Key` from `appsettings.json`. Set `Jwt__Key` to a private random value.

### Key endpoints

- `GET /api/ProductCategories` — list categories
- `PUT /api/ProductCategories/{id}` — Admin-only category rename/description update
- `GET /api/Products/by-category/{id}` — list products (id = 0 for all)
- `PUT /api/Products/{id}` — Admin-only product name, description, category, and code update
- `GET /api/Products/template` — Admin-only Excel import template (`.xlsx`)
- `POST /api/Products/import` — Admin-only Excel import; creates missing categories and upserts products by product code
- `GET /api/Products/export` — Admin-only Excel export of active products and categories
- `GET /api/Contact` — read the public contact details
- `PUT /api/Contact` — Admin-only replacement of the contact detail list (`details` entries have `label`, `value`, `type`, and optional `isEnquiry`; enquiry targets can be phone, WhatsApp, or email; a removed WhatsApp number is retained as the enquiry fallback)
- `GET /api/Carousel` — read the carousel slides
- `PUT /api/Carousel` — Admin-only replacement of carousel slides (image URL, alt text, label, description, and title)
- `POST /api/Carousel/upload-image` — Admin-only upload of a local JPEG, PNG, WebP, or GIF carousel image (up to 10 MB); returns an image URL for the carousel slide
- `POST /api/Auth/login` — returns a JWT for `admin` role
- Admin-only (require `Authorization: Bearer <token>`): create/update/delete categories, create/update/delete products, upload/delete product images, and import/export product spreadsheets. New products and imported rows without a code receive the next numeric product code (`001`, `002`, ...); product codes already assigned during backfill are preserved. Spreadsheet columns are `Product Cate(*)`, `Product Cate Desc`, `Product Code`, `Product(*)`, and `Product Desc`; supplied product codes match case-insensitively.

## Frontend setup (`web/`)

`index.html` is a static file — no build step required. It calls the API at the base URL configured in the `API_BASE` constant near the top of the `SalesPage` component. Update this to point at your deployed API before publishing.

You can serve it via GitHub Pages, or simply open it directly in a browser.

## Editing the website (admin)

Log in with an Admin account and the **Customize your website** panel opens. It covers the slideshow, main heading, products, product groups, offers, client logos, contact details and the About page. Text previews on the page while typing and goes live on Save. **View as visitor** hides the editing tools.

## SEO

- Titles, descriptions, share previews and canonical addresses are in the `<head>` of each page. `index.html` also holds the business details for search engines (JSON-LD).
- `index.html` contains a plain copy of the home text, product names and contact details inside `#root`. Update it, and the JSON-LD, when those change in the admin screens.
- When the site moves to its own domain, replace `https://mactalinmonisha.github.io/onesource-solutions/` everywhere in `web/`, and add the new domain to `ALLOWED_ORIGINS` on the API. `robots.txt` only takes effect at the root of a domain.

## Deployment notes

- The frontend (`web/`) can be hosted for free via GitHub Pages.
- Product photos: create a free [Cloudinary](https://cloudinary.com) account, copy the API environment variable (`cloudinary://key:secret@cloud-name`) from its dashboard, and set it as `CLOUDINARY_URL` on the server. Photos are then kept when the server restarts. Without it, a live server refuses product photo uploads; local development saves to `api/wwwroot/product-images`. About, carousel and client logo uploads still use the server's own disk.
- The backend (`api/`) needs a host that can run a .NET app with a PostgreSQL database (e.g. Render, Railway, Azure App Service). Update the frontend's `API_BASE` and the backend's `AllowedOrigins`/connection string accordingly once deployed.

## Image credits

The built-in photos are used under the [Unsplash License](https://unsplash.com/license), which allows free commercial use without permission or attribution. Licences were checked on 2026-12-18.

| Used in | Photo | Photographer |
|---|---|---|
| Carousel slide 1 | [Network patch panel](https://unsplash.com/photos/40XgDxBfYXM) | Jordan Harrison |
| Carousel slide 2 | [Circuit diagram](https://unsplash.com/photos/EUsVwEOsblE) | Adi Goldstein |
| Carousel slide 3 | [Analytics dashboard](https://unsplash.com/photos/JKUTrJ4vK00) | Luke Chesser |
| About page | [Server racks](https://unsplash.com/photos/M5tzZtFCOfs) | Taylor Vick |
| Solutions menu card | [Laptop with charts](https://unsplash.com/photos/hpjSkU2UYSU) | Carlos Muza |

Images uploaded through the admin screens are not covered by this list. Only upload images you own or have a licence to use.
