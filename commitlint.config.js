// Format attendu: type(portée): description en minuscules en anglais
//      feat(server): added dices calculations
//      fix(web): corrected a bug
//      chore(deps): updated EF Core
// Types autorisés (config-conventional):
//      build, chore, cli, docs, feat, fix, perf, refactor, revert, style, test

export default {
    extends: ['@commitlink/config-conventional'],
    rules: {
        // La portée est facultative, mais si elle est présente elle doit être dans cette liste
        // Garder cette liste identique à 'scopes' dans .github/workflow/pr-title.yml
        'scope-enum': [
            2,
            'always',
            [
                'server',
                'web',
                'mobile',
                'api-client',
                'design-tokens',
                'data',
                'docs',
                'ci',
                'deps',
                'deps-dev',
                'repo',
            ],
        ],
        // Lignes longues tolérées dans le corps (URL, traces d'erreur...): simple avertissement
        'body-max-line-length': [1, 'always', 100],
    },
};
