interface Conversation {
    id: string;
    title: string;
}

interface ChatMessage {
    role: string;
    text: string;
}

const chatForm = document.getElementById('chatForm') as HTMLFormElement;
const messageText = document.getElementById('messageText') as HTMLInputElement;
const chatMessages = document.getElementById('chatMessages') as HTMLElement;
const currentConversationId = document.getElementById('currentConversationId') as HTMLInputElement;
const conversationList = document.getElementById('conversationList') as HTMLElement;
const btnCancel = document.getElementById('btnCancel') as HTMLButtonElement;
const btnSend = document.getElementById('btnSend') as HTMLButtonElement;
let currentAbortController: AbortController | null = null;
let hasPendingApproval = false;

// Load conversations on page load
document.addEventListener('DOMContentLoaded', async () => {
    await loadConversations();

    const firstConversation = conversationList.querySelector<HTMLElement>('[data-conversation-id]');

    if (firstConversation) {
        const id = firstConversation.dataset.conversationId!;
        currentConversationId.value = id;
        markConversationAsActive(id);
        loadConversation(id);
    } else {
        await createNewChat();
    }
});

// Load conversations from the API and populate the conversation list
async function loadConversations(): Promise<Conversation[]> {
    const response = await fetch('/api/chat/GetConversations');
    if (!response.ok) return [];

    const conversations = (await response.json()) as Conversation[];
    conversationList.innerHTML = '';

    // Populate the conversation list
    conversations.forEach(conversation => {
        const row = document.createElement('div');
        row.className = 'conversation-row';

        // Create a button for each conversation
        const button = document.createElement('button');
        button.className = "conversation-item";
        button.dataset.conversationId = conversation.id;
        button.textContent = conversation.title;

        // highlight the active conversation
        if (conversation.id === currentConversationId.value) {
            button.classList.add('active');
        }

        const deleteButton = document.createElement('button');
        deleteButton.type = "button";
        deleteButton.className = "conversation-delete";
        deleteButton.dataset.deleteConversationId = conversation.id;
        deleteButton.textContent = "x";

        row.appendChild(button);
        row.appendChild(deleteButton);
        conversationList.appendChild(row);
    });

    return conversations;
}

// Register New Chat
const btnNewChat = document.getElementById('btnNewChat');
btnNewChat?.addEventListener("click", async () => {
    await createNewChat();
});

async function createNewChat(): Promise<void> {
    const response = await fetch('/api/chat/NewChat', { method: 'POST' });
    if (!response.ok) return;

    const data = (await response.json()) as { id: string };
    currentConversationId.value = data.id;
    await loadConversations();
    await loadConversation(data.id);
    markConversationAsActive(data.id);
}

// Register new message submission
chatForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    const text = messageText.value.trim();
    if (!text) return;

    messageText.value = '';

    if (!currentConversationId.value) {
        await createNewChat();
    }

    addMessage('User', text);
    const assistantMessageDiv = addMessage('AI', '');
    const assistantMessageBody = assistantMessageDiv.querySelector<HTMLElement>(".message-body")!;

    setProcessingControls(true);

    const abortController = new AbortController();
    currentAbortController = abortController;

    try {
        const response = await fetch('/api/chat/send', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ conversationId: currentConversationId.value || null, text }),
            signal: abortController.signal
        });

        if (!response.ok || !response.body) {
            assistantMessageBody.textContent = 'Unable to get a response from the AI.';
            return;
        }

        // The server sends the cumulative response text with each event,
        // so the whole body is re-rendered as markdown on every update.
        await readStreamedResponse(response, (delta) => {
            renderMarkdownInto(assistantMessageBody, delta);
            scrollToBottom();
        });

        await loadConversations();
        markConversationAsActive(currentConversationId.value);
    } catch (error) {
        if (error instanceof DOMException && error.name === "AbortError") {
            markReponseAsCancelled(assistantMessageBody);
            return;
        }

        throw error;
    } finally {
        setProcessingControls(false);
    }
});

function markReponseAsCancelled(aiMessageBody: HTMLElement): void {
    const hasContent = (aiMessageBody.textContent ?? '').trim().length > 0;

    const note = document.createElement('div');
    note.className = 'cancelled-note';
    note.textContent = hasContent ? '[cancelled]' : '[Response cancelled.]';

    aiMessageBody.appendChild(note);
    scrollToBottom();
}

function markConversationAsActive(id: string): void {
    document.querySelectorAll<HTMLElement>('.conversation-item').forEach(item => {
        item.classList.toggle('active', item.dataset.conversationId === id);
    });
}

async function loadConversation(id: string): Promise<void> {
    const response = await fetch(`/api/chat/GetConversation?id=${id}`);
    const data = (await response.json()) as any;

    chatMessages.innerHTML = '';
    hasPendingApproval = false;

    for (const message of data.messages) {
        addMessage(message.role, message.text);
    }

    if (data.pendingApproval) {
        addApprovalRequest(data.pendingApproval);
    }

    scrollToBottom();
}

// adds a message to the chat window with the specified role and text
function addMessage(role: string, text: string): HTMLElement {
    const div = document.createElement('div');
    div.className = `message ${getCssClass(role)}`;

    div.innerHTML = `
        <div class="message-header">${getLabel(role)}</div>
        <div class="message-body"></div>
    `;

    const body = div.querySelector<HTMLElement>('.message-body')!;
    if (role === 'AI') {
        renderMarkdownInto(body, text);
    } else {
        body.textContent = text;
    }

    chatMessages.appendChild(div);
    scrollToBottom();

    return div;
}

// Renders markdown text into the element as sanitized HTML with code highlighting
function renderMarkdownInto(element: HTMLElement, markdown: string): void {
    const html = DOMPurify.sanitize(marked.parse(markdown, { breaks: true }));
    element.innerHTML = html;

    element.querySelectorAll('pre code').forEach(block => {
        hljs.highlightElement(block);
    });
}

conversationList.addEventListener('click', async (event) => {
    const deleteButton = (event.target as HTMLElement).closest<HTMLElement>('[data-delete-conversation-id]');

    if (deleteButton) {
        await deleteConversation(deleteButton.dataset.deleteConversationId!);
        return;
    }

    const button = (event.target as HTMLElement).closest<HTMLElement>('[data-conversation-id]');
    if (!button) return;

    const id = button.dataset.conversationId!;
    currentConversationId.value = id;
    await loadConversation(id);
    markConversationAsActive(id);
});

// delete conversation
async function deleteConversation(id: string): Promise<void> {
    if (!confirm('Are you sure you want to delete this conversation?')) return;

    const response = await fetch("/api/chat/DeleteConversation", {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(id)
    });

    const conversations = await loadConversations();
    const wasActiveConversation = currentConversationId.value === id;

    if (!wasActiveConversation) {
        loadConversations();
        markConversationAsActive(currentConversationId.value);
        return;
    }

    if (conversations.length > 0) {
        const firstConversation = conversations[0];
        currentConversationId.value = firstConversation.id;
        await loadConversation(firstConversation.id);
        markConversationAsActive(firstConversation.id);
        return;
    }

    chatMessages.innerHTML = '';
    currentConversationId.value = '';
    await createNewChat();
}

async function readStreamedResponse(response: Response, onDelta: (text: string) => void): Promise<void> {
    const reader = response.body?.getReader();
    const decoder = new TextDecoder();

    let buffer = '';
    while (true) {
        const { done, value } = await reader!.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });
        const lines = buffer.split('\n');
        buffer = lines.pop() || '';
        lines.forEach(line => {
            processStreamEvent(line, onDelta);
        });
    }

    buffer += decoder.decode();

    if (buffer.trim()) {
        processStreamEvent(buffer, onDelta);
    }
}

function processStreamEvent(line: string, onDelta: (text: string) => void): void {
    if (!line.trim()) return;

    const event = JSON.parse(line);
    if (event.type === "StartConversation") {
        currentConversationId.value = event.data.id;
        return;
    }

    if (event.type === "Delta") {
        onDelta(event.data.text ?? "");
        return;
    }

    if (event.type === "ApprovalRequired") {
        addApprovalRequest({
            toolName: event.data.toolName,
            arguments: event.data.arguments
        });

        return;
    }

    if (event.type === "Error") {
        addMessage("System", event.data.message ?? "An error acquired while processing the response.")
    }
}

function getCssClass(role: string): string {
    switch (role) {
        case 'User':
            return 'user';
        case 'AI':
            return 'assistant';
        case 'System':
            return 'system';
        default:
            return 'system';
    }
}

function getLabel(role: string): string {
    switch (role) {
        case 'User':
            return 'You';
        case 'AI':
            return 'AI';
        case 'System':
            return 'System';
        default:
            return 'System';
    }
}

function scrollToBottom(): void {
    chatMessages.scrollTop = chatMessages.scrollHeight;
}

function setProcessingControls(isProcessing: boolean): void {
    btnCancel.disabled = !isProcessing;
    btnSend.disabled = isProcessing || hasPendingApproval;
    messageText.disabled = isProcessing || hasPendingApproval;
}

function addApprovalRequest(approval: any): void {
    hasPendingApproval = true;

    const div = document.createElement('div');
    div.className = 'tool-approval';

    const argumentsList = Object.entries(approval.arguments ?? {})
        .map(([key, value]) => `<li><strong>${key}:</strong> ${value}</li>`)
        .join('');

    div.innerHTML = `
        <h4>The AI wants to perform a sensitive action</h4>
        <p><strong>Tool:</strong> ${approval.toolName}</p>

        ${argumentsList ? `<ul>${argumentsList}</ul>` : ''}

        <div class="approval-actions">
            <button class="btn btn-success" data-approved="true">
                Approve
            </button>
            <button class="btn btn-danger" data-approved="false">
                Reject
            </button>
        </div>
    `;

    div.querySelectorAll<HTMLButtonElement>('[data-approved]').forEach(button => {
        button.addEventListener('click', async () => {
            await resolveApproval(button.dataset.approved === 'true');
        });
    });

    chatMessages.appendChild(div);
    setProcessingControls(false);
    scrollToBottom();
}

async function resolveApproval(approved: boolean): Promise<void> {
    await fetch("/api/chat/ResolveApproval", {
        method: "POST",
        headers: {
            "Content-Type": "application/json"
        },
        body: JSON.stringify({
            conversationId: currentConversationId.value,
            approved
        })
    });

    await loadConversation(currentConversationId.value);
    setProcessingControls(false);
}

btnCancel.addEventListener('click', () => {
    currentAbortController?.abort();
});