# Contribuir com o Pulse

Relatos de problemas e pull requests são bem-vindos. O código original do Pulse usa a licença MIT; as dependências mantêm suas licenças, listadas em [THIRD-PARTY.md](THIRD-PARTY.md).

## Relatar um problema

Abra uma [issue](https://github.com/prbovendorp/pulse/issues) com a versão do Pulse, Windows, CPU/GPU e os passos para reproduzir. Se um sensor estiver ausente, informe qual campo mostra `—`. Em problemas de FPS, indique se ocorre em jogo, navegador ou vídeo, e se a extensão está instalada.

## Preparar o ambiente

- Windows 11 x64, Git e SDK .NET 10.
- Para gerar o instalador: Inno Setup 6.7 ou superior.
- Para os testes JavaScript da extensão: Node.js.

```powershell
git clone https://github.com/prbovendorp/pulse.git
cd pulse
powershell -ExecutionPolicy Bypass -File scripts/build.ps1
powershell -ExecutionPolicy Bypass -File scripts/check.ps1
node tests/browser-extension.test.cjs
```

O build baixa versões fixadas de PresentMon e PawnIO e confere seus hashes. Os testes iniciam um coletor temporário em pipe isolado. Não instale serviço ou driver durante verificações automatizadas.

Para gerar o instalador:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/build-installer.ps1
```

## Padrões do projeto

- C# com quatro espaços, chaves em linhas próprias e nomes claros.
- Interface sem privilégios; acesso elevado somente no coletor/configuração.
- Não inventar medições: valores indisponíveis usam `—`.
- Manter identificação por GPU, preservação de picos e isolamento das fontes de FPS/frametime.
- Preservar as preferências existentes durante atualizações.
- Executar `scripts/check-reminders.ps1`; os lembretes existentes pertencem somente aos comentários de código.

Descreva o problema, a mudança e os testes feitos no pull request. Não inclua `artifacts`, `.tools`, configurações pessoais nem executáveis de dependências nos commits.
