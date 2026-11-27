// Seeds the local database. Mongo runs this once, on the first start with an empty volume.
// To start again from scratch, run `docker compose down -v && docker compose up -d`.
const consentDb = db.getSiblingDB('consent');

consentDb.domains.insertMany([
  { _id: 'demo-shop', displayName: 'Demo Shop', policyVersion: '2025-04' },
]);

const consent = (visitorId, fields) => ({
  _id: `demo-shop:${visitorId}`,
  domainId: 'demo-shop',
  visitorId,
  source: 'banner',
  ...fields,
});

consentDb.consents.insertMany([
  consent('visitor-recent', {
    categories: { necessary: true, preferences: true, statistics: true, marketing: false },
    policyVersion: '2025-04',
    recordedAt: ISODate('2026-11-20T09:14:00Z'),
  }),
  consent('visitor-2025', {
    categories: { necessary: true, preferences: false, statistics: true, marketing: true },
    policyVersion: '2025-04',
    recordedAt: ISODate('2025-05-20T17:40:00Z'),
  }),
  consent('visitor-old-policy', {
    categories: { necessary: true, preferences: true, statistics: true, marketing: true },
    policyVersion: '2024-10',
    recordedAt: ISODate('2026-02-03T12:00:00Z'),
  }),
  consent('visitor-v1', {
    categories: { necessary: true, preferences: true, statistics: true, marketing: true },
    policyVersion: '2025-04',
    recordedAt: null,
    source: 'v1-import',
  }),
]);
