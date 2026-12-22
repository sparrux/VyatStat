const client = '../../../src/frontend/projects/app/src/app/api';

export default {
  api: {
    input: './openapi.json',
    output: {
      // A folder per module (OpenAPI tag)
      mode: 'tags-split',
      target: `${client}/api.ts`,
      schemas: `${client}/model`,
      // Deletes the files of removed operations and schemas: the folder holds generated code only
      clean: true,
      client: 'angular',
      override: {
        // Services on HttpClient for every operation, and httpResource functions for reads (ADR-015)
        angular: { retrievalClient: 'both' },
      },
    },
  },
};
