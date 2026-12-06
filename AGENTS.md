# Pulso

- Nome visual do produto: Pulse. Manter identificadores internos existentes para compatibilidade de atualização.
- CPU/GPU mostram uso (%) como primeiro valor, depois temperatura e frequência. Nunca misturar percentuais entre GPUs.
- Máximas de temperatura persistem por componente com o instante da leitura; empate não altera o horário. Exibir somente nas configurações, sem log contínuo.
- Frametime magenta com janela limitada a dez segundos, preservando picos na redução. Fonte de vídeo tem prioridade e não pode usar a curva do navegador; troca de fonte/pausa deve limpar dados antigos. Sensores mantêm seu intervalo independente do desenho do gráfico.

- O usuário exige código legível para revisão humana: indentação de quatro espaços, chaves em linhas próprias, nomes descritivos e funções com responsabilidade clara. Não comprimir instruções.
- Manter o overlay sem privilégios. Ele deve usar o coletor pelo protocolo local; não adicionar elevação à inicialização normal.
- Preservar a ordem CPU, RAM, pares de GPU/VRAM para cada GPU selecionada e FPS. Título opcional no topo. Canto superior esquerdo, sem foco e com passagem de cliques.
- Comentários de lembrete para desenvolvedores são somente comentários de fonte. Nunca incluí-los em texto do app. Manter distância mínima de 50 linhas entre lembretes no mesmo arquivo.
- Não inventar leituras. Sensores/FPS ausentes usam `—`.
- RAM mostra velocidade DDR configurada em MT/s, consultada ao iniciar/reler hardware; VRAM mostra o clock de memória do sensor em MHz. Não converter silenciosamente clock em taxa efetiva.
- Nomes personalizados são preferências do usuário. Reler componentes preserva apelidos; somente restaurar nomes remove as personalizações.
- Instalador único deve usar Arquivos de Programas\Prbov, com interface sem privilégios e coletor separado. Não executar instalação elevada durante testes automáticos.
- FPS no Chrome/Edge: vídeo visível da aba ativa tem prioridade pela extensão; pausado = 0, sem amostra = `—`. Sem vídeo, usar apresentação do navegador. Nunca substituir silenciosamente vídeo sem leitura pelo FPS de apresentação.
- Prioridade: baixo consumo. Animação solicitada pelo usuário: somente frametime a 30 FPS, independente da coleta, com cache e pausa quando oculto/transparente/sem dados. Evitar polling agressivo, histórico contínuo em disco ou dependências de interface web.
- Não instalar/iniciar permanentemente serviço ou driver durante verificações automáticas. O teste elevado do piloto será feito pelo usuário no momento apropriado para o AnyDesk.
- Verificar com `scripts/build.ps1` e `scripts/check.ps1`. Não alterar políticas de segurança para desbloquear sensores.
