# Segurança do Branchstorm: não confie em ninguém

Levantamento feito com o roteiro da Aula 15 (Autenticação e Segurança): para cada ponto, onde está, por que é risco e o que foi feito. Princípio: **nunca confiar, sempre conferir**. Cada requisição traz um token e é conferida sozinha, inclusive as que um serviço faz para outro.

## Como funciona agora

```mermaid
sequenceDiagram
  participant N as Navegador (Angular)
  participant G as Gateway nginx
  participant U as Usuários
  participant I as Ideias
  participant T as Equipes
  N->>G: POST /user/api/user/auth/google { credential }
  G->>U: (limite 10/min por IP)
  U->>U: confere o ID token do Google
  U-->>N: { user, accessToken (JWT 30 min), expiresAt }
  N->>G: GET /idea/api/idea/{code}  Authorization: Bearer ...
  G->>I: apaga X-User-Code, repassa o Bearer
  I->>I: confere assinatura, emissor, audiência e validade
  I->>T: GET /api/team/{equipe}  (mesmo Bearer)
  T-->>I: 200 se o usuário é membro, 404 se não
  I-->>N: 200, ou 404 se o nó é de outra equipe
```

- **Token de sessão**: JWT HS256 emitido pelo serviço de Usuários depois do login com Google. Claims `sub` (código do usuário), `name`, `email`, `jti`, `iss=branchstorm`, `aud=branchstorm-api`, `exp` = 30 minutos.
- **Chave**: variável de ambiente `Jwt__Secret` (ou `JWT_SECRET`), 32+ bytes. Em produção, sem ela, o `start.sh` sorteia uma por subida (todo mundo entra de novo após restart). Em Development existe uma chave fixa de desenvolvimento, recusada fora de Development.
- **Negar por padrão**: todos os serviços usam `AddBranchstormSecurity()` (pasta `BranchstormInfrastructure/Security`). A política padrão exige token válido com `sub`; o que é público está marcado com `[AllowAnonymous]`: só `POST /api/user/auth/google` e, na API local, `POST /api/user/auth/dev`.
- **Quem é o usuário** vem só do `sub` do token (`User.GetUserCode()`), nunca de `X-User-Code`, de um campo do JSON (`autorCode`) ou da query (`userCode`).

## Autorização por recurso

| Recurso | Regra | Sem permissão |
|---|---|---|
| Equipe | Ver: membro. Alterar membros: Admin ou Owner. Criar: quem cria vira Owner. A equipe nunca fica sem Admin/Owner | 404 para quem não é membro, 403 para membro sem papel |
| Listar equipes | Só as do próprio usuário (`?userCode=` de outra pessoa) | 403 |
| Nó da árvore (ideia) | Decidido pela raiz: autor da raiz lê e escreve; na equipe da raiz Admin, Owner e Collaborator leem e escrevem, Evaluator só lê | 404 (não confirma que existe), 403 para avaliador tentando escrever |
| Filho de um nó | Precisa escrever na árvore do pai; herda a equipe da raiz; autor = usuário do token | idem |
| Hipótese | Criar e registrar resultado: quem escreve no nó. Ler: quem lê o nó. Em lote, nós sem acesso somem da resposta | 404 / 403 |
| Feedback | Comentar e ler: quem lê o nó (avaliadores comentam). Autor = usuário do token | 404 |

Hipóteses e Feedback perguntam ao serviço de Ideias (`GET /api/idea/access?codes=...`) com o token do usuário. Ideias pergunta ao serviço de Equipes da mesma forma. Nenhum serviço confia na palavra de outro: o token vai junto (`ForwardAuthorizationHandler`) e é conferido de novo.

## Levantamento

✅ corrigido · ⚠️ aceito por enquanto · 📝 próximo passo

| # | Ponto | Onde | Risco | Situação |
|---|---|---|---|---|
| 1 | Login era escolher qualquer usuário numa lista e mandar `X-User-Code` | frontend `login.page`, `auth.interceptor` | Qualquer um vira qualquer um | ✅ produção usa Google + token; a lista ficou só na API local (Development) |
| 2 | Serviços sem autenticação nenhuma | todos os `Program.cs` | Quem alcança a porta lê e apaga tudo | ✅ negar por padrão com JWT |
| 3 | `X-User-Code` chegava aos serviços | nginx | Cabeçalho forjado pelo cliente | ✅ apagado no gateway; serviços ignoram |
| 4 | IDOR: qualquer código abria qualquer equipe, nó, hipótese ou feedback | controllers | Nº 1 do OWASP Top 10 | ✅ autorização por recurso (tabela acima) |
| 5 | Autor de nó e de feedback vinha do JSON | `LinkDto`, `FeedbackDto` | Falar em nome de outra pessoa | ✅ vem do token |
| 6 | Chamadas entre serviços sem identidade | Hipóteses → Ideias | "Porta dos fundos" | ✅ token repassado e conferido |
| 7 | Sem limite de requisições | nginx e serviços | Força bruta, spraying, abuso | ✅ nginx por IP (20 r/s; 10 r/min no login) e serviços por usuário/IP (600/min; 10/min no login), 429 |
| 8 | Sem cabeçalhos de segurança | nginx e serviços | XSS, clickjacking, sniffing | ✅ CSP `default-src 'none'`, nosniff, DENY, Referrer-Policy, Permissions-Policy, HSTS, no-store |
| 9 | Entrada sem limite de tamanho | DTOs | Abuso de armazenamento | ✅ `MaxLength`/`StringLength` em todos os DTOs, até 100 membros/códigos por pedido, corpo de 256 KB no nginx |
| 10 | Erros 500 com detalhes internos | todos | Vazar SQL, caminhos, stack | ✅ mensagem fixa; detalhe só no log. Validação responde 400 |
| 11 | Erro do Google expunha o motivo exato | `AuthController` | Ajuda quem testa tokens | ✅ mensagem fixa |
| 12 | `server_tokens` e cabeçalhos dos serviços | nginx | Mapear versões | ✅ escondidos |
| 13 | SQL | repositórios Dapper | Injeção | ✅ já usava parâmetros em tudo |
| 14 | CORS | nginx | Outro site lendo a API | ✅ já era lista fechada, sem `*` |
| 15 | Token no navegador | frontend | XSS rouba o token | ⚠️ `sessionStorage` + validade de 30 min + CSP (ver PR do frontend). 📝 cookie HttpOnly |
| 16 | "Sair" não invalida uma cópia do token | — | Cópia vale até expirar | ⚠️ validade curta. 📝 versão do token no usuário ("sair de todos os dispositivos") |
| 17 | Busca de usuários devolve e-mails para qualquer logado | `GET /api/user` | Enumeração de e-mails | ⚠️ necessário para convidar membros. 📝 buscar só por e-mail exato |
| 18 | Nós antigos sem autor e sem equipe | banco de Ideias | — | ⚠️ ficam inacessíveis (negar por padrão) |
| 19 | BFF (`BffServiceApi`) não repassa token | BFF | — | ⚠️ não está no deploy. 📝 aplicar `ForwardUserToken()` se voltar a ser usado |
| 20 | Grafana/Prometheus com `latest` | `docker-compose.yml` | Imagem muda sem ninguém ver | 📝 fixar versões (cadeia de suprimentos) |
| 21 | Dependências sem auditoria | `.csproj`, `package-lock.json` | CVE em biblioteca | 📝 `dotnet list package --vulnerable` e `npm audit` no CI |

## Configuração no Render

| Variável | Valor |
|---|---|
| `Jwt__Secret` | 32+ caracteres aleatórios (ex.: `openssl rand -base64 48`). Trocar se vazar: todo mundo entra de novo |
| `Google__ClientId` | Client ID OAuth do Google (já pedido pelo login com Google) |

## Rodando local

`appsettings.Development.json` do serviço de Usuários liga `Auth:AllowDevLogin`: a tela de login da API local lista os usuários e chama `POST /api/user/auth/dev { code }` para receber um token. Essa rota responde 404 fora de Development, mesmo com a chave ligada.
