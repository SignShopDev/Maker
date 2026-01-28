# Recommandations pour rendre le projet Open Source Ready

## 📋 Table des matières
1. [Structure et organisation](#structure-et-organisation)
2. [Documentation](#documentation)
3. [Qualité du code](#qualité-du-code)
4. [Tests](#tests)
5. [Internationalisation](#internationalisation)
6. [Configuration et environnement](#configuration-et-environnement)
7. [CI/CD et automatisation](#cicd-et-automatisation)
8. [Sécurité](#sécurité)
9. [Performance](#performance)
10. [Accessibilité](#accessibilité)

---

## 🏗️ Structure et organisation

### ✅ Points positifs actuels
- Structure claire avec séparation `components/`, `api/`, `routes/`
- Utilisation de TypeScript
- Composants UI bien organisés

### 🔧 Améliorations recommandées

#### 1. Réorganiser la structure des dossiers
```
src/
├── app/                    # Configuration de l'app (providers, etc.)
│   ├── providers.tsx
│   └── query-client.ts
├── features/               # Features par domaine métier
│   ├── files/
│   │   ├── components/
│   │   ├── hooks/
│   │   ├── types/
│   │   └── utils/
│   ├── layout/
│   │   ├── components/
│   │   ├── hooks/
│   │   └── types/
│   └── pdf/
│       ├── components/
│       └── hooks/
├── shared/                 # Code partagé
│   ├── components/         # Composants UI réutilisables
│   ├── hooks/
│   ├── lib/
│   ├── types/
│   └── utils/
├── api/                    # Appels API
│   ├── client.ts           # Configuration axios/fetch
│   ├── endpoints/
│   └── types/
└── routes/                 # Routes TanStack Router
```

#### 2. Créer un dossier `types/` pour les types partagés
```typescript
// src/shared/types/index.ts
export * from './file';
export * from './layout';
export * from './api';
```

#### 3. Extraire les constantes
```typescript
// src/shared/constants/index.ts
export const MAX_FILE_SIZE = 50 * 1024 * 1024; // 50 MB
export const ACCEPTED_FILE_TYPES = "application/pdf,image/*";
export const DEFAULT_LAYOUT_CONFIG = { ... };
```

---

## 📚 Documentation

### 🔧 À créer/améliorer

#### 1. README.md complet
```markdown
# Maker - PDF Layout Generator

[Description du projet]

## Features
- Upload de fichiers
- Configuration de layout
- Génération de PDF

## Getting Started
[Instructions d'installation]

## Configuration
[Variables d'environnement]

## Development
[Commandes disponibles]

## Contributing
[Lien vers CONTRIBUTING.md]

## License
[License]
```

#### 2. CONTRIBUTING.md
- Guidelines de contribution
- Standards de code
- Process de PR
- Convention de commits

#### 3. API.md
- Documentation des endpoints
- Exemples de requêtes/réponses
- Schémas de validation

#### 4. CHANGELOG.md
- Historique des versions
- Format Keep a Changelog

#### 5. Documentation des composants
- JSDoc pour les composants publics
- Storybook (optionnel mais recommandé)

---

## 💻 Qualité du code

### 🔧 Améliorations recommandées

#### 1. Extraire la logique métier dans des hooks personnalisés

**Avant** (index.tsx):
```typescript
const [uploadedFiles, setUploadedFiles] = useState<UploadedFile[]>([]);
// ... beaucoup de logique
```

**Après**:
```typescript
// src/features/files/hooks/useFileUpload.ts
export function useFileUpload() {
  const [files, setFiles] = useState<UploadedFile[]>([]);
  // ... logique encapsulée
  return { files, uploadFile, removeFile, updateQuantity };
}

// Dans index.tsx
const { files, uploadFile, removeFile, updateQuantity } = useFileUpload();
```

#### 2. Créer un client API centralisé

**Avant** (makerApi.ts):
```typescript
const response = await fetch(`${MAKER_API_URL}/api/file/upload`, {...});
```

**Après**:
```typescript
// src/api/client.ts
class ApiClient {
  private baseURL: string;
  
  async request<T>(endpoint: string, options?: RequestInit): Promise<T> {
    // Gestion d'erreurs centralisée
    // Retry logic
    // Logging
  }
}

// src/api/endpoints/files.ts
export const fileEndpoints = {
  upload: (file: File) => apiClient.post<FileUploadResponse>('/api/file/upload', formData),
  delete: (id: string) => apiClient.delete(`/api/file/${id}`),
};
```

#### 3. Améliorer la gestion d'erreurs

```typescript
// src/shared/lib/errors.ts
export class ApiError extends Error {
  constructor(
    message: string,
    public statusCode: number,
    public data?: unknown
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

// Utilisation avec error boundaries
```

#### 4. Ajouter des validations avec Zod côté client

```typescript
// src/shared/schemas/file.ts
export const fileUploadSchema = z.object({
  file: z.instanceof(File)
    .refine((f) => f.size <= MAX_FILE_SIZE, "File too large")
    .refine((f) => ACCEPTED_TYPES.includes(f.type), "Invalid file type"),
});
```

#### 5. Extraire les messages UI en constantes

```typescript
// src/shared/constants/messages.ts
export const MESSAGES = {
  file: {
    uploadSuccess: "Fichier uploadé",
    uploadError: "Échec de l'upload",
    deleteSuccess: "Fichier supprimé",
    // ...
  },
} as const;
```

---

## 🧪 Tests

### 🔧 À implémenter

#### 1. Configuration de test
```json
// package.json
{
  "scripts": {
    "test": "vitest",
    "test:ui": "vitest --ui",
    "test:coverage": "vitest --coverage"
  },
  "devDependencies": {
    "@testing-library/react": "^14.0.0",
    "@testing-library/jest-dom": "^6.1.0",
    "@testing-library/user-event": "^14.5.0",
    "vitest": "^1.0.0",
    "@vitest/ui": "^1.0.0"
  }
}
```

#### 2. Tests unitaires pour les utilitaires
```typescript
// src/shared/lib/utils.test.ts
import { describe, it, expect } from 'vitest';
import { cn } from './utils';

describe('cn', () => {
  it('should merge class names', () => {
    expect(cn('foo', 'bar')).toBe('foo bar');
  });
});
```

#### 3. Tests de composants
```typescript
// src/features/files/components/FileList.test.tsx
import { render, screen } from '@testing-library/react';
import { FileList } from './FileList';

describe('FileList', () => {
  it('should render empty state', () => {
    render(<FileList files={[]} />);
    expect(screen.getByText('Aucun fichier uploadé')).toBeInTheDocument();
  });
});
```

#### 4. Tests d'intégration pour les hooks
```typescript
// src/features/files/hooks/useFileUpload.test.ts
import { renderHook, act } from '@testing-library/react';
import { useFileUpload } from './useFileUpload';

describe('useFileUpload', () => {
  it('should add file on upload', async () => {
    const { result } = renderHook(() => useFileUpload());
    // ...
  });
});
```

---

## 🌍 Internationalisation

### 🔧 À implémenter

#### 1. Utiliser react-i18next ou similar
```typescript
// src/shared/i18n/config.ts
import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';

i18n.use(initReactI18next).init({
  resources: {
    en: { translation: require('./locales/en.json') },
    fr: { translation: require('./locales/fr.json') },
  },
  lng: 'en',
  fallbackLng: 'en',
});
```

#### 2. Extraire tous les textes
```json
// src/shared/i18n/locales/en.json
{
  "file": {
    "uploadSuccess": "File uploaded",
    "uploadError": "Upload failed",
    "deleteSuccess": "File deleted"
  }
}
```

#### 3. Utiliser dans les composants
```typescript
import { useTranslation } from 'react-i18next';

function FileList() {
  const { t } = useTranslation();
  return <p>{t('file.uploadSuccess')}</p>;
}
```

---

## ⚙️ Configuration et environnement

### 🔧 Améliorations

#### 1. Créer .env.example
```env
# API Configuration
VITE_MAKER_API_URL=http://localhost:5000

# Feature Flags
VITE_ENABLE_ANALYTICS=false
```

#### 2. Validation des variables d'environnement
```typescript
// src/shared/config/env.ts
import { z } from 'zod';

const envSchema = z.object({
  VITE_MAKER_API_URL: z.string().url().default('http://localhost:5000'),
});

export const env = envSchema.parse(import.meta.env);
```

#### 3. Configuration centralisée
```typescript
// src/shared/config/index.ts
export const config = {
  api: {
    baseURL: env.VITE_MAKER_API_URL,
    timeout: 30000,
  },
  app: {
    name: 'Maker',
    version: import.meta.env.VITE_APP_VERSION,
  },
} as const;
```

---

## 🔄 CI/CD et automatisation

### 🔧 À implémenter

#### 1. GitHub Actions workflow
```yaml
# .github/workflows/ci.yml
name: CI
on: [push, pull_request]
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - uses: pnpm/action-setup@v2
      - run: pnpm install
      - run: pnpm test
      - run: pnpm lint
      - run: pnpm build
```

#### 2. Pre-commit hooks avec Husky
```json
// package.json
{
  "scripts": {
    "prepare": "husky install",
    "lint-staged": "lint-staged"
  },
  "lint-staged": {
    "*.{ts,tsx}": ["eslint --fix", "prettier --write"]
  }
}
```

#### 3. Automatisation des releases
- Semantic versioning
- Auto-generate CHANGELOG
- GitHub releases

---

## 🔒 Sécurité

### 🔧 Améliorations

#### 1. Validation des entrées utilisateur
- Valider les types de fichiers côté client ET serveur
- Sanitizer les noms de fichiers
- Limiter la taille des fichiers

#### 2. Headers de sécurité
```typescript
// vite.config.ts
export default defineConfig({
  server: {
    headers: {
      'X-Content-Type-Options': 'nosniff',
      'X-Frame-Options': 'DENY',
      'X-XSS-Protection': '1; mode=block',
    },
  },
});
```

#### 3. Gestion des secrets
- Ne jamais commiter les secrets
- Utiliser des variables d'environnement
- Documenter les secrets nécessaires

---

## ⚡ Performance

### 🔧 Optimisations

#### 1. Code splitting
```typescript
// Lazy load des composants lourds
const PdfPreview = lazy(() => import('@/components/pdfs/PdfPreview'));
```

#### 2. Memoization
```typescript
// Utiliser React.memo pour les composants coûteux
export const FileItem = React.memo(({ file, ... }) => {
  // ...
});
```

#### 3. Virtualisation pour les grandes listes
```typescript
// Si FileList devient très long
import { useVirtualizer } from '@tanstack/react-virtual';
```

#### 4. Optimisation des images
- Utiliser des formats modernes (WebP, AVIF)
- Lazy loading des images
- Responsive images

---

## ♿ Accessibilité

### 🔧 Améliorations

#### 1. ARIA labels
```typescript
<Button
  aria-label="Supprimer le fichier"
  onClick={handleRemove}
>
  <Trash2Icon aria-hidden="true" />
</Button>
```

#### 2. Navigation au clavier
- Tous les éléments interactifs doivent être focusables
- Ordre de tabulation logique
- Raccourcis clavier documentés

#### 3. Contraste des couleurs
- Vérifier avec des outils (WCAG AA minimum)
- Mode sombre accessible

#### 4. Screen readers
- Textes alternatifs pour les icônes
- Messages d'état annoncés
- Landmarks ARIA

---

## 📦 Dépendances

### 🔧 Nettoyage

#### 1. Supprimer les dépendances inutilisées
```bash
# Vérifier avec depcheck
pnpm add -D depcheck
pnpm depcheck
```

#### 2. Mettre à jour les dépendances
```bash
pnpm update --latest
```

#### 3. Documenter les choix
- Pourquoi cette librairie ?
- Alternatives considérées
- Maintenance status

---

## 🎨 Standards de code

### 🔧 À définir

#### 1. Prettier configuration
```json
// .prettierrc
{
  "semi": true,
  "singleQuote": true,
  "tabWidth": 2,
  "trailingComma": "es5"
}
```

#### 2. ESLint rules strictes
```javascript
// eslint.config.js
rules: {
  '@typescript-eslint/no-explicit-any': 'error',
  '@typescript-eslint/explicit-function-return-type': 'warn',
  'react-hooks/exhaustive-deps': 'error',
}
```

#### 3. Convention de nommage
- Composants: PascalCase
- Hooks: camelCase avec préfixe `use`
- Utilitaires: camelCase
- Types: PascalCase
- Constantes: UPPER_SNAKE_CASE

---

## 📝 Checklist Open Source Ready

- [ ] README.md complet et à jour
- [ ] CONTRIBUTING.md avec guidelines
- [ ] LICENSE file (MIT, Apache 2.0, etc.)
- [ ] CHANGELOG.md
- [ ] .env.example
- [ ] Tests unitaires (>80% coverage)
- [ ] Tests d'intégration
- [ ] Documentation API
- [ ] CI/CD configuré
- [ ] Pre-commit hooks
- [ ] Code en anglais (ou i18n)
- [ ] Accessibilité (WCAG AA)
- [ ] Sécurité auditée
- [ ] Performance optimisée
- [ ] Dependencies à jour
- [ ] Code review process
- [ ] Issue templates
- [ ] PR templates

---

## 🚀 Priorités

### Phase 1 - Essentiel (Semaine 1-2)
1. ✅ Restructurer les dossiers
2. ✅ Extraire la logique dans des hooks
3. ✅ Créer client API centralisé
4. ✅ README.md complet
5. ✅ .env.example
6. ✅ Tests de base

### Phase 2 - Qualité (Semaine 3-4)
1. ✅ Tests complets
2. ✅ Documentation composants
3. ✅ CI/CD
4. ✅ Internationalisation
5. ✅ Accessibilité

### Phase 3 - Polish (Semaine 5+)
1. ✅ Performance optimisations
2. ✅ Storybook
3. ✅ E2E tests
4. ✅ Monitoring/analytics

---

## 📚 Ressources

- [Open Source Guide](https://opensource.guide/)
- [Semantic Versioning](https://semver.org/)
- [Keep a Changelog](https://keepachangelog.com/)
- [Conventional Commits](https://www.conventionalcommits.org/)
