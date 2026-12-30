---
name: chani-frontend-ui
description: Build React + TypeScript + Tailwind UI components for Chani Lashes (hero, service cards, visual booking calendar, form vs DM choice, cancel confirmation page, and admin dashboard).
---

# Chani Lashes Frontend UI Skill

## Visual Identity
- Brand: **Chani Lashes** (`spray tan | lash & brow lift`).
- Palette: Warm beige/champagne backgrounds (`#FAF6F0`, `#F3ECE2`), espresso text (`#2C221E`), bronze/gold accents (`#B08968`, `#C5A059`).
- Typography: Serif headings (*Cormorant Garamond* or *Playfair Display*), sans-serif body (*Inter* / *Plus Jakarta Sans*).
- Language: All user-facing UI text in **Serbian (Latin)**.

## Key UX Flows
- Service selection -> visual calendar day picker -> clickable time slots fetched via TanStack Query.
- Clear visual separation between:
  - **"Rezerviši odmah"** (form with full name, phone, email — locks slot).
  - **"Zakaži u DM"** (copies prefilled Serbian message with selected service & slot, shows toast, opens `https://www.instagram.com/chanilashes/`).
- `/otkazi?token=...` page shows booking summary fetched from API and a confirmation button that sends `POST /api/appointments/cancel`.