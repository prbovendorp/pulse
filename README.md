# Pulse 0.4.2 — piloto para Windows 11 x64

<p align="center"><img src="assets/Pulso.png" width="110" alt="Logo Pulse: monitor com traço de pulso em ciano"></p>

**CPU, GPU, memórias, FPS e frametime em um overlay personalizável sobre a área de trabalho.**

**[Baixar o instalador para Windows](https://github.com/prbovendorp/pulse/releases/latest)** · [Reportar um problema](https://github.com/prbovendorp/pulse/issues) · [Contribuir](CONTRIBUTING.md)

Windows 11 x64 · Interface em português · C# / .NET · Código original sob licença [MIT](LICENSE).

*Windows 11 hardware-monitoring overlay with CPU/GPU usage, temperatures and clocks, RAM/VRAM, FPS and a magenta frametime chart. Native desktop UI with a separate local collector.*

## Instalar e usar

1. Abra a [versão mais recente](https://github.com/prbovendorp/pulse/releases/latest) e baixe `Pulse-Setup-0.4.2-win-x64.exe` em **Assets**.
2. Feche uma versão anterior do Pulse e execute o instalador normalmente. O mesmo arquivo instala ou atualiza, preservando as preferências.
3. Aceite a permissão de administrador para configurar o coletor. A interface do Pulse funciona como usuário comum. O driver de sensores PawnIO é opcional quando necessário.
4. Abra as configurações pelo ícone na bandeja. Ajuste título, fonte, tamanho, transparência e GPUs monitoradas.

Não é necessário instalar o SDK .NET para usar o executável. O runtime está incluído. Destino: `Arquivos de Programas\Prbov`.

Para o FPS/frametime do **vídeo da aba ativa** no Chrome/Edge, use a integração opcional: [instruções da extensão](extension/LEIA-ME.txt). O carregamento da extensão é concluído no navegador.

## Aparência

![Configurações do Pulse em tema escuro](docs/images/settings-dark.png)

![Overlay do Pulse com frametime magenta](docs/images/overlay.png)

As imagens mostram o aplicativo/renderizador com **dados ilustrativos**. Sensores ausentes aparecem como `—`.

## Recursos

- Uso, temperatura e frequência de CPU e GPUs, com seleção de várias GPUs.
- Uso e velocidade de RAM e VRAM, com nomes de componentes editáveis.
- FPS do aplicativo em primeiro plano; integração opcional para vídeo em Chrome/Edge.
- Frametime magenta com histórico de dez segundos e animação com alvo de 30 FPS.
- Escolha do monitor do overlay e operação na bandeja, com coleta em segundo plano.
- Recordes de temperatura, frequência, consumo e RAM/VRAM com data/hora, somente nas configurações.
- Indicação de limitação térmica quando o sensor/driver fornece um sinal explícito.
- Fundo translúcido, fonte e escala ajustáveis, título e ocultação ao aproximar o mouse.
- Tema das configurações acompanha o Windows, prévia e recolhimento à bandeja.

## Licença e participação

O código original do Pulse é disponibilizado sob a [licença MIT](LICENSE), com copyright de prbovendorp. As dependências mantêm suas licenças e avisos: [componentes de terceiros e fontes correspondentes](THIRD-PARTY.md).

Sugestões, relatos e contribuições são bem-vindos em [Issues](https://github.com/prbovendorp/pulse/issues) e pull requests. Consulte [CONTRIBUTING.md](CONTRIBUTING.md) para compilar e testar. O projeto está em evolução; a compatibilidade das medições depende do hardware, driver e APIs utilizadas.

## Fluidez do frametime na versão 0.4.1

O gráfico do overlay e da prévia anima a aproximadamente 30 FPS, independente das consultas ao coletor (200 ms) e do intervalo dos sensores. O relógio monotônico move a curva entre pacotes, reutilizando o fundo, os textos e a superfície. Um pequeno buffer visual de 250 ms para apresentações e 600 ms para vídeo permite revelar segmentos já medidos de forma contínua, preservando os picos. Não são criadas medições intermediárias. A animação pausa com o gráfico desligado, janela oculta, overlay transparente ou amostras expiradas; não há acúmulo de desenhos pendentes na interface.

Monitor local com overlay transparente no canto superior esquerdo, CPU, RAM, pares GPU/VRAM, FPS e frametime em magenta, bandeja do sistema e serviço separado da interface. Código C# com indentação de quatro espaços. A identidade Pulse usa o monitor/cardiograma em ciano, estático.

## Novidades da versão 0.4

- Configurações com navegação lateral, cartões, prévia e tema do Windows. A prévia identifica dados ao vivo ou ilustrativos; leituras reais ausentes continuam como `—`.
- CPU e GPU mostram uso (%) antes da temperatura e frequência. CPU usa o sensor CPU Total; cada GPU usa seu sensor GPU Core ou, na ausência, o maior uso entre seus motores D3D, sem somá-los. Não equivale a prometer a mesma agregação por motores do Gerenciador de Tarefas.
- Temperaturas máximas por componente e instante da leitura ficam somente nas configurações. O coletor retém em memória os picos entre consultas; a interface mescla e salva os recordes nas preferências. Persistem entre aberturas, substituindo temperatura e horário apenas em leituras estritamente maiores. Não há log de todas as temperaturas. A coleta depende do aplicativo/coletor ativos e do intervalo dos sensores; não captura picos entre amostras.
- Frametime opcional: últimos dez segundos, curva magenta, unidade ms e animação visual a 30 FPS enquanto necessário. Sensores mantêm o intervalo escolhido. Cada pacote preserva mínimos/máximos de janelas de 100 ms, até 200 pontos, para manter picos sem transmitir todos os quadros. Aplicativos usam intervalos entre apresentações da mesma cadeia; vídeo usa intervalos observados pela extensão, com limitações de agendamento do navegador. Pausa, expiração e mudança de fonte limpam/substituem o histórico. Não é latência de entrada nem tempo isolado da GPU. Sem gravação do gráfico no disco.
- FPS usa valor 10% maior que na versão anterior: 17,6 pt com texto normal de 13 pt; rótulo mantém tamanho normal.
- Aproximação do mouse considera largura e altura 10% maiores (5% de margem por lado), sem alterar a posição ou o tamanho visível. O overlay fica totalmente transparente nessa região e recupera a imagem atual ao sair.
- Um único `Pulse-Setup-0.4.2-win-x64.exe` instala ou atualiza. Mantém o AppId do instalador anterior, a pasta Prbov e as preferências. Substitui os atalhos Pulso por Pulse e atualiza o destino da inicialização automática quando já habilitada.

Os nomes internos `Pulso.exe`, `PulsoCollector`, pipes, chave de inicialização e pasta de preferências são mantidos para compatibilidade com versões anteriores. O nome apresentado ao usuário é Pulse.

## Configurações do painel

- **Atualização:** 0,5 s a 5 s, em passos de 0,5 s; padrão de 2 s. Controla a leitura real de sensores. Com frametime visível, o painel consulta os dados em cache a cada 200 ms; o vídeo fornece lotes a cada 0,5 s.
- **Escala:** 50% a 200%, aplicada a fundo, texto e espaçamentos. Altura e largura são calculadas automaticamente. O painel se reduz para caber na tela se o conteúdo ou a escala ultrapassar a área disponível.
- **Título:** linha opcional acima dos dados, até 80 caracteres. Em branco, não ocupa espaço.
- **Componentes:** opção de exibir os nomes de CPU, RAM, GPUs e VRAM. Os nomes vêm do sistema e podem ser editados e salvos individualmente. **Reler componentes do PC** atualiza a detecção sem apagar os apelidos; **Restaurar nomes do sistema** remove os apelidos. Selecione várias GPUs por caixas de seleção; cada uma terá GPU e VRAM próprias. Nenhuma marcada usa seleção automática. GPUs sem leitura exibem `—`, preservando a separação de dados.
- **Tema:** Aparência, Componentes e Funcionamento seguem o modo claro/escuro do Windows e recebem eventos de mudança de preferência; alto contraste usa cores do sistema.
- **Transparência ao passar o mouse:** ativada por padrão. A área arredondada do painel fica totalmente invisível enquanto o cursor estiver dentro e reaparece ao sair. A opção pode ser desativada em Aparência. O cursor é consultado a cada 100 ms, sem hook global; a superfície só é reapresentada na transição ou nas atualizações normais dos dados.
- **Coletor antigo:** a interface continua mostrando os dados compatíveis e informa quando é necessário atualizar o coletor para as novas funções. A revisão 4 acrescenta uso de CPU/GPU e frametime. O instalador atualiza esse coletor; a alternativa manual fica em **Funcionamento → Instalar / atualizar coletor**.

Os lembretes para desenvolvedores estão somente em comentários de arquivos fonte, com intervalo mínimo de 50 linhas entre mensagens. `scripts/check-reminders.ps1` verifica o limite e impede uso do texto fora de comentário nos arquivos auditados. Não há mensagem de contribuição na interface.

## Executar

### Instalador único

Abra normalmente `artifacts/installer/Pulse-Setup-0.4.2-win-x64.exe` e aceite o UAC da instalação. O mesmo arquivo faz instalação nova ou atualização da existente. Ele instala a interface em `%ProgramFiles%\Prbov` e o coletor em `%ProgramFiles%\Prbov\Collector`, com atalho no menu Iniciar. O runtime e as dependências estão incluídos; a tarefa de instalar PawnIO é opcional, oferecida quando o driver não é detectado. A interface aberta ao concluir usa o usuário original, sem privilégios. Feche a cópia anterior antes de instalar.

Se já usa a extensão, recarregue-a em `chrome://extensions` ou `edge://extensions` e recarregue as abas com vídeo para ativar o novo frametime. O instalador prepara os arquivos e a ponte; o navegador continua controlando a ativação da extensão.

Os apelidos e demais preferências ficam em `%LOCALAPPDATA%\Pulso\settings.json` e são preservados na atualização e desinstalação. O desinstalador remove o serviço e os arquivos do Pulso; mantém PawnIO, pois pode ser compartilhado por outros programas. A extensão continua exigindo a conclusão manual em Chrome/Edge, como descrito abaixo.

### Executável com configuração manual

1. Gere o pacote com `powershell -ExecutionPolicy Bypass -File scripts/build.ps1` (SDK .NET 10).
2. Abra `artifacts/app/Pulso.exe` como usuário comum. O runtime está incluído.
3. Na configuração ou na bandeja, escolha **Configurar coletor**. Apenas essa configuração solicita administrador e instala o serviço `PulsoCollector` em `%ProgramFiles%\Prbov\Collector`.
4. O aplicativo permanece sem privilégios. A conexão com o serviço é automática.

O acesso à CPU nessa versão do LibreHardwareMonitor depende do **PawnIO 2 ou superior**. Se estiver ausente, a configuração oferece abrir o instalador oficial assinado incluído no pacote. É uma etapa inicial, não uma exigência de executar a interface como administrador. A opção pode ser recusada; sensores dependentes do driver ficarão indisponíveis. Remover o coletor não desinstala o PawnIO, pois outros programas podem utilizá-lo.

O pacote de entrada é um executável; o serviço, suas bibliotecas, o PresentMon e eventuais componentes de acesso aos sensores precisam de arquivos locais. As licenças acompanham o pacote. Não é um aplicativo estritamente portátil após configurar o serviço.

Não é necessário nem recomendado abrir o overlay com “Executar como administrador”. A configuração inicial e as atualizações do serviço podem provocar o UAC e precisam ser feitas em um momento compatível com seu acesso remoto. O comportamento pelo AnyDesk ainda precisa ser validado.

## Controles

O painel tem fundo escuro translúcido e cantos arredondados. A opacidade padrão é 55% (45% transparente), ajustável entre 20% e 85% nas configurações. A transparência afeta o fundo; as letras permanecem opacas, com suavização. O painel inteiro continua deixando os cliques passarem.

Cinco fontes podem ser escolhidas e aplicadas imediatamente: Segoe UI, Segoe UI Variable Text, Bahnschrift (padrão escolhido), Calibri e Cascadia Code. As fontes precisam existir no Windows; se uma estiver ausente, o sistema usa uma substituta. `artifacts/font-options.png` compara as opções com dados simulados. Rótulos e valores usam colunas alinhadas mesmo nas fontes proporcionais.

O rótulo FPS acompanha o tamanho normal das linhas; somente o valor usa fonte de 17,6 pt quando a fonte normal está em 13 pt. A cor acompanha o inteiro exibido: abaixo de 30, vermelho (#FF4D5E); de 30 a 59, amarelo (#FFCA28); de 60 a 120, verde (#30D778); acima de 120, azul (#24BDFF). O valor indisponível `—` fica neutro. A classificação usa o mesmo arredondamento da exibição, evitando, por exemplo, um `60` amarelo por causa de uma leitura de 59,9.

- Clique direito na bandeja: mostrar/ocultar, ligar/desligar FPS, configurações, instalar/atualizar/remover coletor e sair.
- Clique duplo: configurações.
- `Ctrl + Alt + F10`: mostrar/ocultar o overlay, se a combinação estiver disponível.
- **Instalar extensão de vídeo (Chrome / Edge)**: abre um assistente que prepara a ponte, detecta os navegadores, abre a página de extensões no navegador escolhido e permite copiar o caminho ou abrir a pasta. O pacote ainda é local: o usuário precisa ativar Modo de desenvolvedor e concluir Carregar sem compactação no navegador. Não há alteração de políticas nem edição de perfis para forçar instalação.
- Fechar ou minimizar as configurações recolhe a janela à bandeja.
- Inicializar com o Windows é opcional, desativado por padrão. A entrada aponta para a localização atual do executável; movê-lo exige redefinir essa opção.

## Medições e limitações

- CPU/GPU: sensores consultados conforme intervalo configurado, de 0,5 s a 5 s, enquanto houver cliente. O amostrador funciona separado do atendimento do pipe para não alongar cada intervalo com o tempo de leitura.
- CPU: temperatura de pacote/Tctl-Tdie preferida; na ausência, maior temperatura de CPU disponível. Clock: média dos clocks de núcleos disponíveis no LibreHardwareMonitor. É uma escolha provisória do piloto, explicitamente diferente de garantir o mesmo número do Gerenciador de Tarefas. Não representa necessariamente clock efetivo.
- RAM: memória física total menos disponível; valores em GiB, identificados como GB na interface por convenção. A velocidade DDR configurada é informada em MT/s a partir do inventário do Windows/firmware; não é um clock físico instantâneo. O inventário é lido ao iniciar o coletor ou usar **Reler componentes do PC**, evitando consultas WMI a cada atualização. Taxas distintas de módulos aparecem separadas por `/`; dados ausentes usam `— MT/s`.
- GPU: escolha automática prioriza NVIDIA/AMD; seleção manual disponível. Sensores ausentes aparecem como `—`.
- VRAM: memória de GPU usada/total e clock de memória reportado pelo sensor, em MHz, para cada GPU. Esse clock não é convertido em taxa efetiva de transferência de GDDR. GPUs integradas e alguns drivers podem não fornecer esses sensores; memória compartilhada não é apresentada como VRAM dedicada. Clock ausente usa `— MHz`.
- FPS de aplicativos: PresentMon 2.3.1 via ETW, sem injeção no aplicativo. Conta apresentações do processo selecionado; usa a cadeia de apresentação com maior taxa, sem somar cadeias. Janela de aproximadamente um segundo; expira após dois segundos sem quadros.
- Chrome/Edge: o cliente resolve o processo de GPU do navegador (consulta em segundo plano com cache de cinco segundos) para o FPS de apresentação. Essa taxa pode agregar atividade de várias abas ou janelas que compartilham a GPU; não é uma medição isolada da aba.
- Com a extensão instalada, um vídeo visível na aba ativa tem prioridade: `requestVideoFrameCallback` informa os quadros enviados ao compositor por segundo de tempo real. Vídeo pausado/finalizado mostra 0; vídeo iniciando sem amostra mostra `—`. Sem vídeo visível na aba ativa, o Pulso usa a apresentação do navegador. A taxa medida do vídeo não é necessariamente o FPS nominal do arquivo, e pode ser limitada pelo ritmo do navegador/tela.
- A extensão manda somente taxa e estado de vídeo/foco por Native Messaging e pipe do mesmo usuário, sem porta HTTP ou leitura de URL/título para o Pulso. Amostras expiram após 2,5 segundos, e perfis em segundo plano não apagam a leitura do perfil ativo. Páginas internas/protegidas e vídeos em shadow DOM fechado ou reprodutores não HTML podem não fornecer a leitura. Consulte [instruções da extensão](extension/LEIA-ME.txt).
- FPS apresentado não é garantia de quadros efetivamente exibidos, nem contabiliza necessariamente geração de quadros. Outros aplicativos multiprocesso, processos protegidos e APIs não suportadas podem apresentar `—` ou exigir tratamento adicional.
- O leitor do PresentMon acompanha eventos de todos os processos para evitar reiniciar a sessão a cada mudança de foco; apenas o PID selecionado fica em memória. Essa captura é o principal ponto a medir quanto a consumo. Desative FPS na bandeja para comparar.
- Sem capturas CSV, histórico contínuo de sensores ou tráfego de rede na execução normal; são preservados os recordes de temperatura, frequência, consumo, RAM/VRAM e o primeiro sinal explícito de limitação térmica. Diagnósticos do serviço usam a saída de console quando executado interativamente.
- Janela sempre no topo e sem foco, com transparência e passagem de cliques. Não há garantia sobre outras janelas sempre no topo, elementos do sistema em camadas superiores, área segura do UAC, bloqueio ou tela cheia exclusiva.
- O LibreHardwareMonitor pode depender de um driver de sensores. Políticas de segurança do Windows podem impedir sua carga; o Pulso não altera essas políticas.

## Arquitetura

`Pulso.App` (WinForms, usuário comum) → Named Pipe local → `Pulso.Service` (serviço LocalSystem) → LibreHardwareMonitor / PresentMon.

`Pulso.Contracts` define o protocolo JSON versionado. A comunicação recusa acesso pela rede, concede leitura/escrita a usuários interativos e limita o tamanho e a duração da solicitação. Aceita seleção de GPU/PID, ativação de FPS, intervalo de amostragem e solicitação de releitura do hardware. Não executa comandos arbitrários recebidos pelo pipe. Os binários do serviço ficam em Program Files com as permissões herdadas do Windows.

O serviço fica ocioso sem clientes e encerra a captura de FPS após aproximadamente 15 a 18 segundos sem solicitações, respeitando clientes configurados para intervalos de até 5 s. Ao sair da interface, o serviço continua instalado para a próxima execução.

## Desenvolvimento e verificação

- SDK local opcional em `.tools/dotnet`; o script também aceita SDK disponível no PATH.
- `scripts/build.ps1`: publica serviço autocontido e o embute no executável da interface.
- `scripts/build-installer.ps1`: publica a interface sem duplicar o pacote do coletor e gera o instalador único com Inno Setup 6.7 ou superior. Aceita `-CompilerPath`; também detecta `.tools/inno-package/tools/ISCC.exe` e instalações comuns do compilador. Não instala serviço nem driver durante o build.
- `scripts/check.ps1`: verifica FPS, novas configurações e uma instância temporária real do coletor em pipe isolado, sem instalar/alterar o serviço existente. Verifica leituras de todas as GPUs e intervalos de 500 ms e 5000 ms.
- `scripts/New-Icon.ps1`: gera o ícone em múltiplas resoluções a partir do desenho monitor/pulso. `assets/Pulso.svg` é a referência vetorial editável.
- `node tests/browser-extension.test.cjs`: testes do script de vídeo e da seleção de aba/iframe, sem navegador real.
- `dotnet run --project tests/Pulso.Checks -- --browser-only`: protocolo Native Messaging, expiração, prioridade de vídeo e isolamento de processos/perfis.
- `tests/browser-smoke.cjs`: teste de ponta a ponta com Chrome for Testing em perfil isolado, vídeo local gerado a 30 FPS, fullscreen, pausa e remoção do vídeo. Requer as ferramentas locais em `.tools` e a ponte apontando para o executável em teste. Executar antes de abrir a interface atualizada, pois esse teste usa o pipe do navegador.
- Não editar `bin`, `obj` ou `artifacts` manualmente.

O piloto deve ser validado nas três máquinas: sensores, adaptadores, tela/DPI, passagem de cliques, foco, FPS, suspensão/retomada, AnyDesk, instalação/remoção e consumo com FPS ligado/desligado. Metas de consumo serão definidas a partir dessas medições, sem números prometidos antes do teste.

## Terceiros

- LibreHardwareMonitor 0.9.6: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor — MPL-2.0; consultar licença e avisos das dependências em `licenses`.
- PresentMon 2.3.1: https://github.com/GameTechDev/PresentMon — licença MIT em `licenses/PresentMon.txt`.
- PawnIO: instalador oficial assinado distribuído com o LibreHardwareMonitor 0.9.6, com hash verificado no build. Projeto: https://github.com/namazso/PawnIO.Setup. Módulos 0.1.6: https://github.com/namazso/PawnIO.Modules/releases/tag/0.1.6 — LGPL-2.1 em `licenses/PawnIO-Modules.txt`.
- .NET: https://github.com/dotnet — bibliotecas e runtime distribuídos com seus avisos.

## Novidades da versão 0.4.2

- Seleção de monitor em Funcionamento, com retorno à principal se a tela escolhida for desconectada.
- Iniciar na bandeja sem overlay e monitorar em segundo plano. `--minimized` inicia sem abrir janelas.
- Máximas de frequência de CPU/GPU e clock da VRAM com data e hora, além das temperaturas. Sem histórico contínuo; empates preservam o horário. A CPU mantém a média dos clocks dos núcleos disponíveis. Atualize também o coletor para reter picos entre consultas.
- Ctrl+Alt+F10 corrigido: o registro anterior usava Shift no lugar de Alt. Atalho independente da janela do overlay, com aviso de falha de registro.

### Recordes adicionais

As configurações mostram máximos de potência do pacote da CPU e pacote/placa de cada GPU (W), RAM usada e VRAM dedicada usada por GPU (GB), com data e hora. Não soma trilhos de energia nem usa potência só do núcleo como se fosse a placa inteira. Os picos medidos ficam retidos entre consultas pelo coletor revisão 6 e persistem nas preferências mesmo com o overlay oculto. Zero medido é válido; dados ausentes usam —. Não é consumo total do PC nem energia acumulada em Wh.

Limitação térmica mostra somente sinais explícitos de sensores compatíveis ou proteção térmica indicada pelo driver NVIDIA via NVAPI. CPU/AMD/Intel sem indicador compatível mostram —; isso não significa ausência de limitação. O estado atual é separado do primeiro sinal registrado, que fica salvo sem log contínuo e sem regravar cada amostra enquanto ativo. Temperatura alta ou clock menor não são usados para inferir limitação. A indicação depende do driver e não substitui um diagnóstico. Referência: [NVAPI — motivos de redução de desempenho](https://docs.nvidia.com/nvapi/group__oglapi.html).
