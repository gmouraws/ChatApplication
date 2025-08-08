class ChatApp {
    constructor() {
        this.apiUrl = '/api';
        this.hubUrl = '/chathub';
        this.token = localStorage.getItem('token');
        this.user = JSON.parse(localStorage.getItem('user') || 'null');
        this.connection = null;
        this.currentRoomId = null;
        this.chatRooms = [];

        this.initializeApp();
    }

    async initializeApp() {
        if (this.token && this.user) {
            await this.showChatInterface();
            await this.loadChatRooms();
            await this.initializeSignalR();
        } else {
            this.showAuthInterface();
        }
    }

    showAuthInterface() {
        document.getElementById('auth-section').classList.remove('d-none');
        document.getElementById('chat-section').classList.add('d-none');

        document.getElementById('loginForm').addEventListener('submit', (e) => this.handleLogin(e));
        document.getElementById('registerForm').addEventListener('submit', (e) => this.handleRegister(e));
    }

    async showChatInterface() {
        document.getElementById('auth-section').classList.add('d-none');
        document.getElementById('chat-section').classList.remove('d-none');

        document.getElementById('currentUser').textContent = this.user?.email || 'User';
        document.getElementById('logoutBtn').addEventListener('click', () => this.logout());
        document.getElementById('messageForm').addEventListener('submit', (e) => this.sendMessage(e));
        document.getElementById('createRoomBtn').addEventListener('click', () => this.createRoom());
    }

    async handleLogin(e) {
        e.preventDefault();
        const email = document.getElementById('loginEmail').value;
        const password = document.getElementById('loginPassword').value;

        try {
            const response = await fetch(`${this.apiUrl}/auth/login`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({ email, password })
            });

            if (response.ok) {
                const data = await response.json();
                this.token = data.token;
                this.user = data.user;

                localStorage.setItem('token', this.token);
                localStorage.setItem('user', JSON.stringify(this.user));

                await this.showChatInterface();
                await this.loadChatRooms();
                await this.initializeSignalR();
            } else {
                const error = await response.text();
                alert('Login failed: ' + error);
            }
        } catch (error) {
            console.error('Login error:', error);
            alert('Login failed: ' + error.message);
        }
    }

    async handleRegister(e) {
        e.preventDefault();
        const username = document.getElementById('registerUsername').value;
        const email = document.getElementById('registerEmail').value;
        const password = document.getElementById('registerPassword').value;
        const confirmPassword = document.getElementById('confirmPassword').value;

        if (password !== confirmPassword) {
            alert('Passwords do not match');
            return;
        }

        try {
            const response = await fetch(`${this.apiUrl}/auth/register`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({ username, email, password, confirmPassword })
            });

            if (response.ok) {
                alert('Registration successful! Please login.');
                document.getElementById('login-tab').click();
            } else {
                const error = await response.text();
                alert('Registration failed: ' + error);
            }
        } catch (error) {
            console.error('Registration error:', error);
            alert('Registration failed: ' + error.message);
        }
    }

    async loadChatRooms() {
        try {
            const response = await fetch(`${this.apiUrl}/chatrooms`, {
                headers: { 'Authorization': `Bearer ${this.token}` }
            });

            if (response.ok) {
                this.chatRooms = await response.json();
                this.renderChatRooms();

                if (this.chatRooms.length > 0 && !this.currentRoomId) {
                    await this.joinRoom(this.chatRooms[0].id);
                }
            } else {
                console.error('Failed to load chat rooms');
            }
        } catch (error) {
            console.error('Error loading chat rooms:', error);
        }
    }

    renderChatRooms() {
        const roomsList = document.getElementById('chatRoomsList');
        roomsList.innerHTML = '';

        this.chatRooms.forEach(room => {
            const roomElement = document.createElement('div');
            roomElement.className = `list-group-item list-group-item-action ${room.id === this.currentRoomId ? 'active' : ''}`;
            roomElement.textContent = room.name;
            roomElement.addEventListener('click', () => this.joinRoom(room.id));
            roomsList.appendChild(roomElement);
        });
    }

    async createRoom() {
        const roomName = prompt('Enter room name:');
        if (!roomName) return;

        try {
            const response = await fetch(`${this.apiUrl}/chatrooms`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Authorization': `Bearer ${this.token}`
                },
                body: JSON.stringify({ name: roomName })
            });

            if (response.ok) {
                await this.loadChatRooms();
            } else {
                alert('Failed to create room');
            }
        } catch (error) {
            console.error('Error creating room:', error);
            alert('Failed to create room');
        }
    }

    async joinRoom(roomId) {
        if (this.currentRoomId === roomId) return;

        if (this.currentRoomId && this.connection) {
            await this.connection.invoke('LeaveRoom', this.currentRoomId);
        }

        this.currentRoomId = roomId;
        const room = this.chatRooms.find(r => r.id === roomId);

        if (room) {
            document.getElementById('currentRoomName').textContent = room.name;
        }

        this.renderChatRooms();

        if (this.connection) {
            await this.connection.invoke('JoinRoom', roomId);
            await this.loadMessages();

            document.getElementById('messageInput').disabled = false;
            document.querySelector('#messageForm button[type="submit"]').disabled = false;
        }
    }

    async loadMessages() {
        if (!this.currentRoomId) return;

        try {
            const response = await fetch(`${this.apiUrl}/chatrooms/${this.currentRoomId}/messages`, {
                headers: { 'Authorization': `Bearer ${this.token}` }
            });

            if (response.ok) {
                const messages = await response.json();
                this.renderMessages(messages);
            }
        } catch (error) {
            console.error('Error loading messages:', error);
        }
    }

    renderMessages(messages) {
        const messagesContainer = document.getElementById('messagesList');
        messagesContainer.innerHTML = '';

        messages.forEach(message => {
            this.addMessageToUI(message.userName, message.content, message.timestamp);
        });
    }

    async initializeSignalR() {
        try {
            this.connection = new signalR.HubConnectionBuilder()
                .withUrl(this.hubUrl, {
                    accessTokenFactory: () => this.token
                })
                .build();

            this.connection.on('ReceiveMessage', (user, message, timestamp) => {
                this.addMessageToUI(user, message, timestamp);
            });

            this.connection.on('UserJoined', (user) => {
                this.addSystemMessage(`${user} joined the room`);
            });

            this.connection.on('UserLeft', (user) => {
                this.addSystemMessage(`${user} left the room`);
            });

            await this.connection.start();
            console.log('SignalR connected');

            if (this.currentRoomId) {
                await this.connection.invoke('JoinRoom', this.currentRoomId);
            }

        } catch (error) {
            console.error('SignalR connection error:', error);
        }
    }

    addMessageToUI(user, message, timestamp) {
        const messagesContainer = document.getElementById('messagesList');

        const messageElement = document.createElement('div');
        messageElement.className = 'message';

        const userElement = document.createElement('strong');
        userElement.textContent = user || 'Unknown';

        const messageText = document.createElement('span');
        messageText.textContent = ': ' + (message || '');

        const timeElement = document.createElement('small');
        const messageTime = timestamp ? new Date(timestamp) : new Date();
        timeElement.textContent = ' (' + messageTime.toLocaleTimeString() + ')';
        timeElement.className = 'timestamp';

        messageElement.appendChild(userElement);
        messageElement.appendChild(messageText);
        messageElement.appendChild(timeElement);

        messagesContainer.appendChild(messageElement);
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    addSystemMessage(message) {
        const messagesContainer = document.getElementById('messagesList');

        const messageElement = document.createElement('div');
        messageElement.className = 'message system-message';
        messageElement.textContent = message;

        messagesContainer.appendChild(messageElement);
        messagesContainer.scrollTop = messagesContainer.scrollHeight;
    }

    async sendMessage(e) {
        e.preventDefault();
        const messageInput = document.getElementById('messageInput');
        const message = messageInput.value.trim();

        if (!message || !this.currentRoomId) return;

        try {
            if (message.startsWith('/stock=')) {
                const stockSymbol = message.substring(7);
                if (stockSymbol) {
                    await this.connection.invoke('SendStockRequest', this.currentRoomId, stockSymbol);
                    messageInput.value = '';
                    return;
                }
            }

            await this.connection.invoke('SendMessage', this.currentRoomId, message);
            messageInput.value = '';

        } catch (error) {
            console.error('Error sending message:', error);
            alert('Failed to send message');
        }
    }

    logout() {
        localStorage.removeItem('token');
        localStorage.removeItem('user');

        if (this.connection) {
            this.connection.stop();
        }

        this.token = null;
        this.user = null;
        this.currentRoomId = null;
        this.chatRooms = [];

        this.showAuthInterface();
    }
}

// Start the app
document.addEventListener('DOMContentLoaded', () => {
    new ChatApp();
});
