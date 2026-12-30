# Chani Lashes

## Pokretanje celog projekta pomoću Docker Compose-a

1. Kopirajte `.env.example` u `.env` i postavite jedinstvene vrednosti za `POSTGRES_PASSWORD` i `ADMIN_PASSWORD`.
2. Iz korena projekta pokrenite `docker compose up -d --build`.
3. Otvorite aplikaciju na `http://localhost:8080`. Admin nalog koristi `ADMIN_USERNAME` i `ADMIN_PASSWORD` iz `.env`.

API logove pregledajte komandom `docker compose logs -f api`; logove svih servisa komandom `docker compose logs -f`. API čeka da PostgreSQL prođe healthcheck, a zatim pri startu primenjuje EF Core migracije. Podešavanje `SEED_INITIAL_DATA=true` (podrazumevano) dodaje početne usluge i radno vreme samo ako nedostaju; postavite ga na `false` da isključite seed.

Za gašenje kontejnera koristite `docker compose down`. Podaci PostgreSQL baze ostaju u named volume-u; `docker compose down -v` briše i bazu.

Mailpit hvata razvojne poruke i dostupan je na `http://localhost:8025`. Za SMTP u drugom okruženju podesite `SMTP_HOST`, `SMTP_SERVER_PORT`, korisničko ime/lozinku i TLS u `.env`.

## Lokalni frontend razvoj

Frontend se pokreće iz `src/frontend` komandom `npm run dev`. U `.env` (ili `src/frontend/.env.local`) podesite `VITE_API_BASE_URL=http://localhost:5187` ako koristite API objavljen na portu 5187.
