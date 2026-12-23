$(function () {
    const $chatWindow = $("#chatWindow");
    const $questionInput = $("#questionInput");
    const $sendButton = $("#sendButton");
    const sessionId = $("#sessionId").val();
    const csrfToken = $('input[name="__RequestVerificationToken"]')
        .first().val();

    function scrollToBottom() {
        $chatWindow.scrollTop($chatWindow[0].scrollHeight);
    }

    function addMessage(role, message) {
        const $message = $("<div>")
            .addClass(role === "user" ? "user-message" : "assistant-message");

        $("<div>")
            .addClass("message-content")
            .text(message || "")
            .appendTo($message);

        $chatWindow.append($message);
        scrollToBottom();
    }

    function addSources(sources) {
        if (!Array.isArray(sources) || sources.length === 0)
            return;

        const $container = $("<div>")
            .addClass("source-container")
            .append($("<strong>").text("Sources"));

        sources.forEach(function (source) {
            const $item = $("<div>").addClass("source-item");

            $("<div>")
                .text((source.fileName || "Document") + " - Page " + source.pageNumber)
                .appendTo($item);

            $("<p>")
                .text(source.excerpt || "")
                .appendTo($item);

            $container.append($item);
        });

        $chatWindow.append($container);
        scrollToBottom();
    }

    function getErrorMessage(xhr) {
        if (xhr.responseJSON && xhr.responseJSON.message)
            return xhr.responseJSON.message;

        if (xhr.status === 401 || xhr.status === 403)
            return "Your session may have expired. Please sign in again.";

        if (xhr.status === 400)
            return "The question could not be sent. Please check it and try again.";

        return "The assistant couldn't complete your request. Please try again.";
    }

    function sendMessage() {
        const question = $questionInput.val().trim();
        if (!question || $sendButton.prop("disabled"))
            return;

        if (!csrfToken) {
            addMessage("assistant", "The request security token is missing. Refresh the page and try again.");
            return;
        }

        $(".welcome-message", $chatWindow).remove();
        addMessage("user", question);
        $questionInput.val("");
        $sendButton.prop("disabled", true);

        const $loading = $("<div>")
            .addClass("assistant-message loading-message")
            .text("DocuMind is thinking...");
        $chatWindow.append($loading);
        scrollToBottom();

        $.ajax({
            url: "/Chat/Ask",
            type: "POST",
            contentType: "application/json",
            headers: {
                RequestVerificationToken: csrfToken
            },
            data: JSON.stringify({
                sessionId: sessionId,
                documentId: $("#documentSelector").val() || null,
                question: question
            })
        })
            .done(function (response) {
                addMessage("assistant", response.answer);
                addSources(response.sources);
            })
            .fail(function (xhr) {
                addMessage("assistant", getErrorMessage(xhr));
            })
            .always(function () {
                $loading.remove();
                $sendButton.prop("disabled", false);
                $questionInput.trigger("focus");
                scrollToBottom();
            });
    }

    $sendButton.on("click", sendMessage);

    $questionInput.on("keydown", function (event) {
        if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            sendMessage();
        }
    });

    $(".suggestion").on("click", function () {
        $questionInput.val($(this).text().trim());
        sendMessage();
    });
});
