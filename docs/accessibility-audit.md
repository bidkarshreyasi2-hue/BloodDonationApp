# Donora WCAG 2.1 AA Accessibility & Usability Audit Report

This document details the accessibility improvements and usability refactorings implemented across the **Donora** Blood Donation platform to achieve full compliance with **WCAG 2.1 Level AA** standards.

---

## 1. Colour Contrast Ratio Audit Table

All text, icons, and interactive UI component pairs were measured against WCAG 2.1 Success Criterion **1.4.3 Contrast (Minimum)** requiring at least **4.5:1** for regular body text and **3.0:1** for large text/graphical elements.

| File / Context | Element / Variable Pair | Before Hex (FG / BG) | Before Ratio | After Hex (FG / BG) | After Ratio | WCAG 2.1 AA Status |
|---|---|---|:---:|---|:---:|:---:|
| `light-theme.css` | `--success` on `--bg-card` | `#27AE60` / `#FFFFFF` | 2.87:1 | `#196F3D` / `#FFFFFF` | **6.21:1** | **Pass** |
| `light-theme.css` | `--success` on `--success-light` | `#27AE60` / `#E8F8F5` | 2.62:1 | `#196F3D` / `#E8F8F5` | **5.67:1** | **Pass** |
| `light-theme.css` | `--warning` on `--bg-card` | `#D4AC0D` / `#FFFFFF` | 2.16:1 | `#8A5800` / `#FFFFFF` | **6.04:1** | **Pass** |
| `light-theme.css` | `--warning` on `--warning-light` | `#D4AC0D` / `#FEF9E7` | 2.05:1 | `#8A5800` / `#FEF9E7` | **5.73:1** | **Pass** |
| `light-theme.css` | `--info` on `--bg-card` | `#2980B9` / `#FFFFFF` | 4.30:1 | `#1B6A9C` / `#FFFFFF` | **5.85:1** | **Pass** |
| `light-theme.css` | `--info` on `--info-light` | `#2980B9` / `#EBF5FB` | 3.89:1 | `#1B6A9C` / `#EBF5FB` | **5.29:1** | **Pass** |
| `light-theme.css` | `--text-muted` on `--bg-card` | `#9CA3AF` / `#FFFFFF` | 2.54:1 | `#595959` / `#FFFFFF` | **7.00:1** | **Pass** |
| `light-theme.css` | `--text-muted` on `--bg-default` | `#9CA3AF` / `#F8F9FA` | 2.41:1 | `#595959` / `#F8F9FA` | **6.65:1** | **Pass** |
| `dark-theme.css` | `--primary` on `--bg-card` | `#E74C3C` / `#1A1A2E` | 4.46:1 | `#FF7875` / `#1A1A2E` | **6.66:1** | **Pass** |
| `dark-theme.css` | `--primary` on `--primary-light` | `#E74C3C` / `#3D1C1A` | 3.98:1 | `#FF7875` / `#3D1C1A` | **5.94:1** | **Pass** |
| `dark-theme.css` | `--danger` on `--bg-card` | `#E74C3C` / `#1A1A2E` | 4.46:1 | `#FF7875` / `#1A1A2E` | **6.66:1** | **Pass** |
| `dark-theme.css` | `--info` on `--bg-card` | `#3498DB` / `#1A1A2E` | 5.41:1 | `#5DADE2` / `#1A1A2E` | **6.94:1** | **Pass** |
| `dark-theme.css` | `--info` on `--info-light` | `#3498DB` / `#1A364A` | 3.99:1 | `#5DADE2` / `#1A364A` | **5.11:1** | **Pass** |
| `dark-theme.css` | `--text-muted` on `--bg-card` | `#6B7280` / `#1A1A2E` | 3.53:1 | `#9CA3AF` / `#1A1A2E` | **6.72:1** | **Pass** |
| `dark-theme.css` | `--text-muted` on `--bg-default` | `#6B7280` / `#0E0E1B` | 3.96:1 | `#9CA3AF` / `#0E0E1B` | **7.54:1** | **Pass** |
| `site.css` | `--admin-low` on `--admin-low-bg` | `#B7791F` / `#FDF6ED` | 3.39:1 | `#8A5800` / `#FDF6ED` | **5.63:1** | **Pass** |
| `site.css` | `.metric-card small` on white | `#9B8B8B` / `#FFFFFF` | 3.25:1 | `#595959` / `#FFFFFF` | **7.00:1** | **Pass** |
| `site.css` | `.card.bg-danger .text-muted` | `#9B8B8B` / `#FDF0F0` | 2.93:1 | `#595959` / `#FDF0F0` | **6.30:1** | **Pass** |
| `site.css` | `.admin-sidebar-subtitle` on nav | `#8B2020` / `#0F1923` | 1.96:1 | `#E57373` / `#0F1923` | **5.94:1** | **Pass** |
| `_EmergencyAlert.cshtml` | Urgent banner text on red bar | `#FFFFFF` / `#DC3545` | 4.53:1 | `#FFFFFF` / `#A81E27` | **7.29:1** | **Pass** |

---

## 2. Accessibility Issues, Locations, Fixes and Status Table

| Issue ID | Category | Location | Problem / Violation | Fix Implemented | Status |
|:---:|---|---|---|---|:---:|
| **A11Y-01** | Contrast | `wwwroot/css/light-theme.css` | `--success`, `--warning`, `--info`, `--text-muted` had insufficient contrast (< 4.5:1) | Upgraded tokens to `#196F3D`, `#8A5800`, `#1B6A9C`, `#595959` (all $\ge 5.29:1$) | **Fixed** |
| **A11Y-02** | Contrast | `wwwroot/css/dark-theme.css` | `--primary`, `--danger`, `--info`, `--text-muted` failed contrast on dark card and tint backgrounds | Adjusted to accessible coral `#FF7875`, sky blue `#5DADE2`, and light muted `#9CA3AF` | **Fixed** |
| **A11Y-03** | Contrast | `wwwroot/css/site.css` | Subtitle text, metric card subtitles, and warning stock badges failed contrast threshold | Replaced low-contrast grays and amber with `#595959`, `#8A5800`, and `#E57373` | **Fixed** |
| **A11Y-04** | Forms | `Views/Donor/Register.cshtml` | Capitalized red labels (`text-danger text-uppercase`), unlinked labels, missing autocomplete & error binding | Converted to sentence-case dark labels, added `for`/`id`, `autocomplete` (name, tel, email, address, etc.), and `aria-describedby` | **Fixed** |
| **A11Y-05** | Forms | `Views/BloodRequest/Create.cshtml` | Red uppercase labels, unlinked inputs, missing autocomplete attributes | Converted to dark sentence-case, bound labels to inputs via `for`/`id`, added `autocomplete` and `aria-describedby` | **Fixed** |
| **A11Y-06** | Forms | `Views/Account/*Login.cshtml` | Login views (User, Admin, Hospital, BloodBank) used red all-caps labels without input associations | Updated to dark sentence-case labels, explicitly linked `for`/`id`, added `autocomplete="username"` and `autocomplete="current-password"` | **Fixed** |
| **A11Y-07** | Forms | `wwwroot/js/site.js` | Forms lacked real-time feedback on keystroke and did not auto-focus invalid inputs on submit | Added dynamic input validation listener (`input`/`change`) and auto-focus with smooth scroll to first invalid field on form submission | **Fixed** |
| **A11Y-08** | Urgent Banner | `Views/Shared/_EmergencyAlert.cshtml` | Emergency banner only displayed text without a clear action button and had poor contrast (`#DC3545`) | Darkened red background to `#A81E27` (7.29:1), added accessible "View Request" and "Respond" buttons with prominent `:focus-visible` styling | **Fixed** |
| **A11Y-09** | Stock Cards | `Views/Shared/_BloodInventoryHeatmap.cshtml` & `Views/Inventory/Index.cshtml` | Inconsistent stock threshold logic (< 10 vs < 5), static "Updated" label without relative time | Created `BloodStockHelper.cs` with unified thresholds (< 5 Critical, 5-15 Low, > 15 Good) and `GetRelativeTime()` ("Updated 5 min ago") | **Fixed** |
| **A11Y-10** | Stock Cards | `Views/Home/Index.cshtml` | Public landing page lacked the synchronized live stock cards | Embedded `<partial name="_BloodInventoryHeatmap" />` to synchronize public landing page with admin views | **Fixed** |
| **A11Y-11** | Admin Sync | `Controllers/AdminController.cs` & `_AdminLayout.cshtml` | Admin "Emergency Cases" card counted expired requests, disagreeing with donor emergency banner | Filtered emergency requests by `r.RequiredDate >= DateTime.Today`, aligning dashboard card with the emergency alert banner | **Fixed** |
| **A11Y-12** | Navigation | `Views/Shared/*.cshtml` (All 5 layouts) | Keyboard users could not bypass navigation headers to reach page content | Added `.skip-link` ("Skip to main content") at top of `<body>` pointing to `<main id="main-content" tabindex="-1">` in all layouts | **Fixed** |
| **A11Y-13** | Screen Readers | `Views/Account/*.cshtml`, `Views/Donor/*.cshtml` | Password toggle buttons were icon-only with no accessible names | Added `aria-label="Toggle password visibility"` to all 10 password eye toggle buttons | **Fixed** |
| **A11Y-14** | Screen Readers | `_UserLayout.cshtml` & `_AdminLayout.cshtml` | Notification bells and sidebar toggles lacked accessible labels and real-time announcements | Added `aria-label` to icon links and `aria-live="polite"` with `aria-atomic="true"` on dynamic badge elements | **Fixed** |
| **A11Y-15** | Keyboard | `wwwroot/js/site.js` & `wwwroot/css/theme.css` | Dark mode and sidebar toggles did not respond properly to keyboard activation or indicate state | Added keyboard handlers (Enter/Space), toggling `aria-pressed`, `aria-label`, and `aria-expanded` with global `:focus-visible` 3px outline | **Fixed** |
| **A11Y-16** | Perception | Multiple views | Stock and urgent statuses relied heavily on color alone | Ensured every badge and status element contains clear textual status descriptors alongside color cues | **Fixed** |
| **A11Y-17** | Typography & Zoom | `wwwroot/css/theme.css` & `site.css` | Missing base 16px font declaration; layouts could clip at 200% zoom | Set `html { font-size: 16px; }` and `body { font-size: 1rem; line-height: 1.6; }`; replaced fixed heights with flexible wrappers for 200% zoom | **Fixed** |

---

## 3. Detailed Verification Breakdown

### 1. Colour Contrast & Visual Styling
- Verified all color pairs against WCAG AA requirements using automated relative luminance calculations ($L_1/L_2$).
- Eliminated all low-contrast elements across both light and dark themes.
- Dark theme primary and danger accents use `#FF7875`, providing `6.66:1` contrast against dark navy surfaces.

### 2. Forms Accessibility & Autocomplete Standards
- Replaced aggressive red capital labels with high-contrast, sentence-case dark labels (`class="form-label fw-semibold text-dark"`).
- All labels have explicit `for` attributes matched to input `id` attributes.
- Validation message spans are bound to inputs via `aria-describedby="[field]-error"`.
- Autocomplete tags assigned properly:
  - `autocomplete="name"` on Full Name and Requester Name.
  - `autocomplete="email"` / `autocomplete="username"` on email inputs.
  - `autocomplete="tel"` on contact phone numbers.
  - `autocomplete="new-password"` on registration and reset forms.
  - `autocomplete="current-password"` on login forms.
  - `autocomplete="street-address"`, `address-level1` (state), `address-level2` (city), `postal-code` (PIN).
- Form validation triggers on user keystrokes (`input`/`change` events) and auto-focuses the first invalid input on submit with smooth scrolling.

### 3. Urgent Banner Enhancements
- Banner background updated to `#A81E27` with crisp white text (`7.29:1` contrast ratio).
- Action buttons added: "View Request" (`/BloodRequest/Confirmation/{id}`) and "Respond" (`tel:{phone}`).
- Visible focus styles applied via `.emergency-btn:focus-visible` with a 3px white outline and 2px offset.

### 4. Stock Heatmap & Inventory Cards Synchronization
- Created `BloodDonationApp.Helpers.BloodStockHelper` providing:
  - `GetStockStatus(int units)`:
    - **Critical**: $< 5$ units (`bg-danger`)
    - **Low**: $5 \le \text{units} \le 15$ (`bg-warning`)
    - **Good**: $> 15$ units (`bg-success`)
  - `GetRelativeTime(DateTime dt)`: Human-readable relative time ("Updated 5 min ago", "Updated just now", etc.).
- Both `_BloodInventoryHeatmap.cshtml` and `Views/Inventory/Index.cshtml` use this shared method, guaranteeing consistency across public and administrative views.
- Embedded `_BloodInventoryHeatmap.cshtml` into `Views/Home/Index.cshtml`.

### 5. Admin Dashboard Emergency Sync
- Updated `AdminController.Index()` and `_AdminLayout.cshtml` to filter emergency requests by `r.RequiredDate >= DateTime.Today`.
- The Admin dashboard "Emergency Cases" metric card and sidebar badge now reflect the exact active requests shown in the donor emergency banner.

### 6. Keyboard & Screen Reader Operability
- **Skip Link:** Added `<a href="#main-content" class="skip-link">Skip to main content</a>` to all 5 layout templates (`_Layout`, `_UserLayout`, `_AdminLayout`, `_HospitalLayout`, `_BloodBankLayout`).
- **Main Landmark:** Replaced generic containers with `<main id="main-content" tabindex="-1">`.
- **Icon-Only Controls:** Added descriptive `aria-label` to all 10 password toggles, notification bells, and hamburger menu triggers.
- **ARIA Live Regions:** Added `aria-live="polite"` and `aria-atomic="true"` to notification and emergency badges so updates are announced non-intrusively.
- **Keyboard Navigation:** Sidebar and dark mode toggles can be focused and activated via Enter or Space, keeping ARIA states (`aria-pressed`, `aria-expanded`) synchronized.
- **Visual Focus:** Defined global `:focus-visible` outline (`3px solid var(--primary); outline-offset: 2px`).

### 7. Typography & 200% Zoom
- Base font size established at `16px` (`1rem`) on `html` and `body` with `1.6` line-height.
- Responsive breakpoints allow text scaling up to 200% without horizontal body scroll, truncation, or layout clipping.
