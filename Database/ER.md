```mermaid
erDiagram
    UTENTI ||--o{ ORDINI : effettua
    ORDINI ||--|{ DETTAGLI_ORDINE : contiene
    PRODOTTI ||--o{ DETTAGLI_ORDINE : include

    UTENTI {
        int id PK
        string nome
        string email UK
        datetime creato_il
    }
    ORDINI {
        int id PK
        int utente_id FK
        datetime data_ordine
        string stato
    }
    PRODOTTI {
        int id PK
        string nome
        decimal prezzo
        int scorte
    }
    DETTAGLI_ORDINE {
        int id PK
        int ordine_id FK
        int prodotto_id FK
        int quantita
    }
